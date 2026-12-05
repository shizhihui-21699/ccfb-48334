using BillAudit.Domain;

namespace BillAudit.Services;

/// <summary>
/// 纸质商业汇票背书审验与追索对象判定服务。
/// <para>
/// 法条口径以《中华人民共和国票据法》（2004 年修正）为准，并参照
/// 《最高人民法院关于审理票据纠纷案件若干问题的规定》（法释〔2000〕32 号，经2020年修正）相关条文：
/// 背书连续（第31条）、背书不得附条件与部分背书（第33条）、背书人"不得转让"（第34条）、
/// 质押/委托收款背书（第35条）、到期后背书（第36条）、追索连带责任与回头背书（第61、68、69条）。
/// </para>
/// </summary>
public sealed class BillEndorsementAuditor
{
    /// <summary>
    /// 执行背书审验并生成完整报告。
    /// </summary>
    public AuditReport Audit(AuditRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var face = request.Face;
        var endorsements = NormalizeIndex(request.Endorsements);
        var confirmations = request.NameConfirmations
            ?? new Dictionary<string, string>(StringComparer.Ordinal);

        var issues = new List<AuditIssue>();
        var links = new List<LinkAudit>();
        var blocked = false;
        var needsEvidence = false;
        var firstOverdueTransferIndex = (int?)null;

        // 当前票据占有人：随每手背书移转，初始为票面收款人。
        var currentHolder = face.Payee;
        // 当前占有人是否仅享有质权/代理权（经由质押或委托收款背书取得）。
        var currentKind = EndorsementKind.Transfer;
        // 各主体首次作为被背书人出现的顺位（出票人记为 0），用于回头背书追索裁剪。
        var firstAcquirePosition = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            [NameMatcher.Normalize(face.Payee)] = 0
        };
        // 已作为"不得转让"记载人的主体及其背书顺位。
        var restrictedEndorsers = new Dictionary<string, int>(StringComparer.Ordinal);

        if (endorsements.Count == 0)
        {
            issues.Add(new AuditIssue(IssueSeverity.Info, "NO_ENDORSEMENT",
                "票据无背书记录，票面收款人为持票人，可凭票行使付款请求权。"));
        }

        // 出票人票面记载"不得转让"：票据丧失流通性，其后的转让背书不发生票据法上的效力。
        if (face.MarkedNonTransferable && endorsements.Count > 0)
        {
            blocked = true;
            issues.Add(new AuditIssue(IssueSeverity.Blocker, "DRAWER_NON_TRANSFERABLE",
                "出票人在票面记载\"不得转让\"，该票据不得背书转让；其后的背书不发生票据法上的效力，"
                + "持票人不能依背书取得票据权利（票据法第27条第2款及票据司法解释第48条精神）。"));
        }

        foreach (var e in endorsements)
        {
            // 1) 日期合法性。
            if (e.Date is { } d)
            {
                if (d < face.IssueDate)
                {
                    blocked = true;
                    issues.Add(new AuditIssue(IssueSeverity.Blocker, "ENDORSE_BEFORE_ISSUE",
                        $"第{e.Index}手背书日期 {d:yyyy-MM-dd} 早于出票日期 {face.IssueDate:yyyy-MM-dd}，背书无效。",
                        e.Index));
                }
            }

            // 2) 出票人"不得转让"后的转让/质押背书效力阻断（阻断标记已在循环前登记，此处逐手留痕）。
            if (face.MarkedNonTransferable && e.Kind != EndorsementKind.Collection)
            {
                issues.Add(new AuditIssue(IssueSeverity.Warning, "TRANSFER_AFTER_DRAWER_RESTRICTION",
                    $"第{e.Index}手背书发生于出票人\"不得转让\"记载之后，不发生票据法上的转让效力。",
                    e.Index));
            }

            // 3) 背书连续性：本手背书人必须与前手被背书人（或票面收款人）为同一主体。
            var match = NameMatcher.Match(currentHolder, e.Endorser);
            var resolved = false;
            if (match == LinkMatch.FuzzyNeedsEvidence)
            {
                var key = $"{e.Index}:{NameMatcher.Normalize(e.Endorser)}";
                if (confirmations.TryGetValue(key, out var confirmedName) &&
                    NameMatcher.Match(confirmedName, currentHolder)
                        is LinkMatch.Exact or LinkMatch.Normalized or LinkMatch.SuffixEquivalent)
                {
                    resolved = true;
                    issues.Add(new AuditIssue(IssueSeverity.Info, "NAME_CONFIRMED",
                        $"第{e.Index}手背书人签章\"{e.Endorser}\"与前手记载\"{currentHolder}\"存在单字差异，"
                        + $"已凭名称确认表（确认名称：{confirmedName}）认定为同一主体，背书连续。",
                        e.Index));
                }
                else
                {
                    needsEvidence = true;
                    issues.Add(new AuditIssue(IssueSeverity.NeedsEvidence, "NAME_FUZZY",
                        $"第{e.Index}手背书人签章\"{e.Endorser}\"与前手被背书人记载\"{currentHolder}\"存在实质性细微差异，"
                        + "系统不能自动认定同一；须取得背书人情况说明或工商登记证明，并在名称确认表补证后方可认定连续。",
                        e.Index));
                }
            }
            else if (match == LinkMatch.Mismatch)
            {
                blocked = true;
                issues.Add(new AuditIssue(IssueSeverity.Blocker, "NAME_MISMATCH",
                    $"第{e.Index}手背书人\"{e.Endorser}\"与前手被背书人\"{currentHolder}\"名称不一致且超出可认定的细微出入范围，"
                    + "背书不连续（票据法第31条）。",
                    e.Index));
            }
            else if (match == LinkMatch.SuffixEquivalent)
            {
                issues.Add(new AuditIssue(IssueSeverity.Info, "NAME_SUFFIX_EQUIVALENT",
                    $"第{e.Index}手\"{currentHolder}\"与\"{e.Endorser}\"仅企业组织形式后缀不同，按同一主体认定，背书连续。",
                    e.Index));
            }
            else if (match == LinkMatch.Normalized)
            {
                issues.Add(new AuditIssue(IssueSeverity.Info, "NAME_NORMALIZED",
                    $"第{e.Index}手签章与记载经繁简/全半角规范化后一致，背书连续。",
                    e.Index));
            }

            links.Add(new LinkAudit(e.Index, currentHolder, e.Endorser, match, resolved));

            // 4) 质押/委托收款被背书人不得再为转让或质押背书（票据法第35条及司法解释第55、57条精神）。
            if (currentKind != EndorsementKind.Transfer && e.Kind != EndorsementKind.Collection)
            {
                blocked = true;
                var holderRole = currentKind == EndorsementKind.Pledge ? "质权人" : "委托收款被背书人";
                var kindText = e.Kind == EndorsementKind.Pledge ? "质押背书" : "转让背书";
                issues.Add(new AuditIssue(IssueSeverity.Blocker, "REENDORSEMENT_AFTER_LIMITED_RIGHT",
                    $"第{e.Index}手{kindText}无效：前手的{holderRole}仅可行使质权/收款代理权，不得再以背书转让票据权利"
                    + "（票据法第35条；委托收款被背书人再为转让/质押背书的，人民法院应当认定无效）。",
                    e.Index));
            }

            // 5) 部分背书（票据法第33条第2款：将汇票金额的一部分转让的背书无效）。
            if (e.EndorsementAmount is { } amt && amt != face.Amount)
            {
                blocked = true;
                issues.Add(new AuditIssue(IssueSeverity.Blocker, "PARTIAL_ENDORSEMENT",
                    $"第{e.Index}手背书金额 {amt:N2} 元与票面金额 {face.Amount:N2} 元不一致，构成部分背书，背书无效"
                    + "（票据法第33条第2款）。",
                    e.Index));
            }

            // 6) 附条件背书：条件不具票据法效力，背书仍有效（第33条第1款），仅作提示。
            if (e.Conditional)
            {
                issues.Add(new AuditIssue(IssueSeverity.Warning, "CONDITIONAL_ENDORSEMENT",
                    $"第{e.Index}手背书附有条件，所附条件不具有汇票上的效力，不影响背书连续性与票据权利（票据法第33条第1款）。",
                    e.Index));
            }

            // 7) 背书人"不得转让"记载（票据法第34条）：其后手再背书转让的，原背书人对后手的被背书人不承担票据责任。
            if (e.MarkedNonTransferable && e.Kind == EndorsementKind.Transfer)
            {
                restrictedEndorsers.TryAdd(NameMatcher.Normalize(e.Endorser), e.Index);
                issues.Add(new AuditIssue(IssueSeverity.Info, "ENDORSER_NON_TRANSFERABLE",
                    $"第{e.Index}手背书人\"{e.Endorser}\"记载\"不得转让\"；其后手再行转让的，该背书人仅对其直接被背书人"
                    + $"\"{e.Endorsee}\"承担票据责任，对再后手不承担保证责任（票据法第34条）。",
                    e.Index));
            }

            // 8) 到期日后的转让背书：依法仅生普通债权转让效力（票据法第36条）。
            if (e.Kind == EndorsementKind.Transfer && e.Date is { } ed && ed > face.DueDate)
            {
                firstOverdueTransferIndex ??= e.Index;
                issues.Add(new AuditIssue(IssueSeverity.Info, "OVERDUE_TRANSFER",
                    $"第{e.Index}手背书日期 {ed:yyyy-MM-dd} 晚于汇票到期日 {face.DueDate:yyyy-MM-dd}，"
                    + "该背书不生票据法上的转让效力，仅按普通债权转让处理；被背书人不享有票据追索权（票据法第36条）。",
                    e.Index));
            }

            // 9) 回头背书：票据债务人为被背书人时，对其原后手无追索权（票据法第69条）。登记其首次取得顺位。
            var endorseeKey = NameMatcher.Normalize(e.Endorsee);
            if (!firstAcquirePosition.TryAdd(endorseeKey, e.Index))
            {
                var firstPos = firstAcquirePosition[endorseeKey];
                issues.Add(new AuditIssue(IssueSeverity.Warning, "CIRCULAR_ENDORSEMENT",
                    $"第{e.Index}手构成回头背书：\"{e.Endorsee}\"曾于第{firstPos}位置取得票据；"
                    + "其对当时自己的后手不享有追索权（票据法第69条）。",
                    e.Index));
            }

            // 状态推进。
            currentHolder = e.Endorsee;
            currentKind = e.Kind;
        }

        var holder = currentHolder;
        var finalKind = currentKind;
        var holderKey = NameMatcher.Normalize(holder);
        var holderFirstPosition = firstAcquirePosition.GetValueOrDefault(holderKey);

        var continuity = blocked
            ? ContinuityVerdict.Broken
            : needsEvidence
                ? ContinuityVerdict.NeedsEvidence
                : ContinuityVerdict.Continuous;

        var capacity = DecideCapacity(face, endorsements, finalKind, blocked, needsEvidence,
            firstOverdueTransferIndex, issues);
        var canClaim = capacity is HolderCapacity.BillRightsHolder
            or HolderCapacity.Pledgee
            or HolderCapacity.CollectionAgent;

        var recourse = RecourseResolver.Resolve(new RecourseContext(
            face, endorsements, restrictedEndorsers,
            holder, holderKey, holderFirstPosition, finalKind, blocked, needsEvidence,
            firstOverdueTransferIndex, issues));

        return new AuditReport
        {
            BillNo = face.BillNo,
            Holder = holder,
            Capacity = capacity,
            Continuity = continuity,
            CanClaimBillRights = canClaim,
            Links = links,
            Issues = issues.OrderBy(i => (int)i.Severity).ThenBy(i => i.EndorsementIndex ?? 0).ToList(),
            RecourseParties = recourse.Parties,
            ExcludedFromRecourse = recourse.Excluded,
            FirstOverdueTransferIndex = firstOverdueTransferIndex
        };
    }

    private static IReadOnlyList<Endorsement> NormalizeIndex(IReadOnlyList<Endorsement> source)
    {
        var result = new List<Endorsement>(source.Count);
        for (var i = 0; i < source.Count; i++)
        {
            var e = source[i];
            result.Add(e.Index == i + 1 ? e : e with { Index = i + 1 });
        }

        return result;
    }

    private static HolderCapacity DecideCapacity(
        BillFace face,
        IReadOnlyList<Endorsement> endorsements,
        EndorsementKind finalKind,
        bool blocked,
        bool needsEvidence,
        int? firstOverdueTransferIndex,
        List<AuditIssue> issues)
    {
        if (blocked)
        {
            // 具体阻断原因已在逐手审验中逐条登记（不另设汇总性阻断，避免阻断计数重复）。
            return HolderCapacity.NotQualified;
        }

        if (firstOverdueTransferIndex is not null)
        {
            issues.Add(new AuditIssue(IssueSeverity.Info, "ORDINARY_ASSIGNEE",
                "持票人系汇票到期日后受让，按普通债权转让的受让人对待，仅可行使一般债权请求权，不享有票据追索权。"));
            return HolderCapacity.OrdinaryAssignee;
        }

        if (needsEvidence)
        {
            issues.Add(new AuditIssue(IssueSeverity.NeedsEvidence, "RIGHTS_PENDING_EVIDENCE",
                "背书连续性存在待补证环节，补证齐全前不认定持票人享有票据权利（票据法第31条但书：非以背书连续证明其权利者，应依法举证）。"));
            return HolderCapacity.NotQualified;
        }

        return finalKind switch
        {
            EndorsementKind.Collection => HolderCapacity.CollectionAgent,
            EndorsementKind.Pledge => HolderCapacity.Pledgee,
            _ => HolderCapacity.BillRightsHolder
        };
    }
}
