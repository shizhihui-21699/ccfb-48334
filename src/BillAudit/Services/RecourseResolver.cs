using BillAudit.Domain;

namespace BillAudit.Services;

/// <summary>追索判定阶段的上下文（由审验引擎装配）。</summary>
internal sealed record RecourseContext(
    BillFace Face,
    IReadOnlyList<Endorsement> Endorsements,
    IReadOnlyDictionary<string, int> RestrictedEndorsers,
    string Holder,
    string HolderKey,
    int HolderFirstPosition,
    EndorsementKind FinalKind,
    bool Blocked,
    bool NeedsEvidence,
    int? FirstOverdueTransferIndex,
    List<AuditIssue> Issues);

/// <summary>
/// 追索对象判定：在背书审验结论之上，按票据法第61、68、69条及第34、35条裁剪可追索债务人清单。
/// </summary>
internal static class RecourseResolver
{
    public static (IReadOnlyList<RecourseParty> Parties,
        IReadOnlyList<(string Name, string Reason)> Excluded) Resolve(RecourseContext ctx)
    {
        var excluded = new List<(string, string)>();

        // 无票据追索权的三类情形：
        // 1) 审验阻断（背书不连续等）；2) 到期日后受让的普通债权人；3) 待补证未完成（权利暂不能行使）。
        if (ctx.Blocked || ctx.FirstOverdueTransferIndex is not null || ctx.NeedsEvidence)
        {
            if (ctx.FirstOverdueTransferIndex is not null)
            {
                excluded.Add((ctx.Holder,
                    "持票人于到期日后受让，仅为普通债权转让的受让人，不享有票据法上的追索权；"
                    + "可依债权转让规则向转让人主张合同债权。"));
            }

            if (ctx.NeedsEvidence)
            {
                excluded.Add((ctx.Holder,
                    "背书连续性存在待补证环节，补证齐全前追索权暂不能行使。"));
            }

            if (ctx.Blocked)
            {
                excluded.Add((ctx.Holder,
                    "持票人主体资格存在阻断性瑕疵，不享有票据追索权。"));
            }

            return (Array.Empty<RecourseParty>(), excluded);
        }

        // 回头背书的极端情形：出票人回持。依票据法第69条，出票人对其前手无追索权；
        // 其与承兑人之间的付款问题依双方资金（基础）关系处理，不生票据追索。
        var drawerKey = NameMatcher.Normalize(ctx.Face.Drawer);
        if (drawerKey == ctx.HolderKey)
        {
            excluded.Add((ctx.Face.Drawer,
                "持票人即出票人，属回头背书的极端情形，出票人对其前手无追索权（票据法第69条）。"));
            if (!string.IsNullOrWhiteSpace(ctx.Face.Acceptor))
            {
                excluded.Add((ctx.Face.Acceptor!,
                    "出票人回持票据时票据关系归于其自身，与承兑人之间依资金关系处理，不适用票据追索（票据法第69条）。"));
            }

            return (Array.Empty<RecourseParty>(), excluded);
        }

        var parties = new List<RecourseParty>();
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);

        // 出票人：担保承兑/付款责任，是最终追索对象（票据法第26、68条）。
        parties.Add(new RecourseParty(ctx.Face.Drawer, RecourseRole.Drawer, null,
            "出票人签发汇票后承担保证承兑和付款的责任，被追索时负清偿义务（票据法第26、68条）。"));
        seenKeys.Add(drawerKey);

        // 承兑人：主债务人；与出票人为同一人时（自承自兑）去重。
        if (!string.IsNullOrWhiteSpace(ctx.Face.Acceptor))
        {
            var acceptorKey = NameMatcher.Normalize(ctx.Face.Acceptor);
            if (acceptorKey != ctx.HolderKey && seenKeys.Add(acceptorKey))
            {
                parties.Add(new RecourseParty(ctx.Face.Acceptor!, RecourseRole.Acceptor, null,
                    "承兑人承兑后成为主债务人，与其他票据债务人对持票人承担连带责任（票据法第44、68条）。"));
            }
        }

        // 委托收款背书的背书人是收款代理人的本人（实质权利人），代理人不得反过来向本人追索。
        foreach (var ce in ctx.Endorsements.Where(e => e.Kind == EndorsementKind.Collection))
        {
            excluded.Add((ce.Endorser,
                $"第{ce.Index}手为委托收款背书，该背书人系收款代理人的本人（票据实质权利人），代理人行使追索权时不得向其本人主张。"));
        }

        var collectionEndorserKeys = ctx.Endorsements
            .Where(e => e.Kind == EndorsementKind.Collection)
            .Select(e => NameMatcher.Normalize(e.Endorser))
            .ToHashSet(StringComparer.Ordinal);

        // 背书人候选：转让背书人与质押背书人。
        // 质押背书的背书人（出质人）对质权人仍负担保付款责任，质权人行使票据权利时可向其追索
        // （票据法第35条第2款、票据司法解释关于票据质权行使的规定）。同一主体多手出现的按一个债务人列示。
        foreach (var e in ctx.Endorsements.Where(e =>
                     e.Kind is EndorsementKind.Transfer or EndorsementKind.Pledge))
        {
            var key = NameMatcher.Normalize(e.Endorser);
            if (!seenKeys.Add(key))
            {
                continue;
            }

            // 持票人自己不是自己的追索对象（取其最后一次作为背书人出现的手位，避免回头闭环上的手位误报）。
            if (key == ctx.HolderKey)
            {
                var lastIndex = ctx.Endorsements
                    .Where(x => NameMatcher.Normalize(x.Endorser) == key)
                    .Max(x => x.Index);
                excluded.Add((e.Endorser,
                    $"第{lastIndex}手背书人即当前持票人本人，不得向自己追索。"));
                continue;
            }

            // 委托收款的本人已在上文排除。
            if (collectionEndorserKeys.Contains(key))
            {
                continue;
            }

            // 回头背书裁剪（第69条）：持票人首次取得票据之后才出现的背书人，都是其原后手，无追索权。
            if (e.Index > ctx.HolderFirstPosition)
            {
                var firstAcquireText = ctx.HolderFirstPosition == 0
                    ? "其作为票面收款人取得票据"
                    : $"其于第{ctx.HolderFirstPosition}手首次取得票据";
                excluded.Add((e.Endorser,
                    $"第{e.Index}手背书人系{firstAcquireText}之后的原后手，"
                    + "回头背书中持票人对其无追索权（票据法第69条）。"));
                continue;
            }

            // "不得转让"裁剪（第34条）：记载人仅对其直接被背书人负责。
            if (ctx.RestrictedEndorsers.TryGetValue(key, out var restrictedIndex))
            {
                var restriction = ctx.Endorsements.First(x => x.Index == restrictedIndex);
                var directEndorseeKey = NameMatcher.Normalize(restriction.Endorsee);
                if (directEndorseeKey != ctx.HolderKey)
                {
                    excluded.Add((e.Endorser,
                        $"第{restrictedIndex}手背书人记载\"不得转让\"，仅对其直接被背书人\"{restriction.Endorsee}\"负责；"
                        + "当前持票人系再后手，不得向其追索（票据法第34条）。"));
                    continue;
                }

                parties.Add(new RecourseParty(e.Endorser, RecourseRole.PriorEndorser, e.Index,
                    $"第{e.Index}手背书人虽记载\"不得转让\"，但当前持票人即其直接被背书人，仍应对持票人承担追索清偿责任（票据法第34条反面解释）。"));
                continue;
            }

            var basis = e.Kind == EndorsementKind.Pledge
                ? $"第{e.Index}手质押背书的出质人，对质权人负担保付款责任，质权人行使票据权利被拒付时可向其追索（票据法第35条第2款、第68条）。"
                : $"第{e.Index}手前手转让背书人，以背书转让汇票后即对其后手承担承兑和付款的保证责任，可被追索（票据法第37、68条）。";
            parties.Add(new RecourseParty(e.Endorser, RecourseRole.PriorEndorser, e.Index, basis));
        }

        return (parties, excluded);
    }
}
