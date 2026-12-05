using BillAudit.Domain;

namespace BillAudit.Samples;

/// <summary>
/// 内置票样库（上编 S01–S18）：正常流转与名称审验类。
/// </summary>
public static partial class SampleCatalog
{
    private const bool Yes = true;
    private const bool No = false;

    public static IReadOnlyList<SampleBill> All() =>
        [.. Part1(), .. Part2()];

    private static IEnumerable<SampleBill> Part1()
    {
        var f = SampleFactory.Face;
        var T = SampleFactory.T;
        var P = SampleFactory.P;
        var C = SampleFactory.C;
        var D = SampleFactory.D;
        var req = SampleFactory.Req;

        // S01 无背书：收款人自持。
        yield return new SampleBill("S01", "收款人自持提示付款",
            "票面收款人未作任何背书，直接持票提示付款。",
            req(f("S01")),
            ExpectedCanClaim: true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous,
            ExpectedRecourseCount: 2, ExpectedBlockerCount: 0);

        // S02 一手转让，连续。
        yield return new SampleBill("S02", "单笔转让背书",
            "收款人将票据转让给供应商，背书连续。",
            req(f("S02"), T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 3, 0);

        // S03 四手连续转让（题述"十几手"的短版，S10 为长链版）。
        yield return new SampleBill("S03", "四手连续转让",
            "经四手转让背书至末端持票人，签章与被背书人记载逐手衔接。",
            req(f("S03"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司"),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司"),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司"),
                T(4, "岭南电子科技股份有限公司", "中原化工原料有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 6, 0);

        // S04 繁简字差异，规范化后连续。
        yield return new SampleBill("S04", "繁简字名称差异",
            "前手记载\"華東鋼鐵貿易有限公司\"，后手签章为简体\"华东钢铁贸易有限公司\"，按繁简规范化认定同一主体。",
            req(f("S04"),
                T(1, "华东钢铁贸易有限公司", "華東鋼鐵貿易有限公司"),
                T(2, "華東鋼鐵貿易有限公司", "江南造船配套有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 3, 0);

        // S05 全半角括号与空白差异。
        yield return new SampleBill("S05", "全角括号与空白差异",
            "被背书人记载含全角括号与空格，签章为半角规范名称，规范化后一致。",
            req(f("S05"),
                T(1, "华东钢铁贸易有限公司", "壳牌（中国） 能源有限公司"),
                T(2, "壳牌(中国)能源有限公司", "江南造船配套有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S06 组织形式后缀差异：有限责任公司 vs 有限公司。
        yield return new SampleBill("S06", "公司组织形式后缀差异",
            "\"江南造船配套有限责任公司\"与\"江南造船配套有限公司\"仅后缀不同，字号一致，按同一主体认定。",
            req(f("S06"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限责任公司"),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S07 单字错别字，待补证。
        yield return new SampleBill("S07", "单字错别字待补证",
            "签章\"岭南电子科技股份有限公司\"误刻为\"岭南电子科枝股份有限公司\"（技/枝一字之差），"
            + "系统不自动认定连续，须人工补证。",
            req(f("S07"),
                T(1, "华东钢铁贸易有限公司", "岭南电子科技股份有限公司"),
                T(2, "岭南电子科枝股份有限公司", "中原化工原料有限公司")),
            false, HolderCapacity.NotQualified, ContinuityVerdict.NeedsEvidence, 0, 0);

        // S08 S07 同案补证后认定连续。
        yield return new SampleBill("S08", "错别字经名称确认表补证",
            "S07 同案，业务部门取得情况说明并在名称确认表登记，补证后背书连续、票据权利恢复。",
            SampleFactory.ReqWithConfirmations(f("S08"),
                new Dictionary<string, string> { ["2:岭南电子科枝股份有限公司"] = "岭南电子科技股份有限公司" },
                T(1, "华东钢铁贸易有限公司", "岭南电子科技股份有限公司"),
                T(2, "岭南电子科枝股份有限公司", "中原化工原料有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S09 主体不一致，硬伤。
        yield return new SampleBill("S09", "名称主体不一致",
            "前手被背书人为\"蜀道物流集团有限公司\"，本手背书人却为\"顺风物流有限公司\"，字号根本不同，背书不连续。",
            req(f("S09"),
                T(1, "华东钢铁贸易有限公司", "蜀道物流集团有限公司"),
                T(2, "顺风物流有限公司", "中原化工原料有限公司")),
            false, HolderCapacity.NotQualified, ContinuityVerdict.Broken, 0, 1);

        // S10 十二手长链，全部连续。
        yield return new SampleBill("S10", "十二手长链连续背书",
            "模拟纸质汇票十余手背书场景，十二手转让逐手衔接、日期均在到期日前。",
            req(f("S10"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(3, 20)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(3, 28)),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司", D(4, 6)),
                T(4, "岭南电子科技股份有限公司", "中原化工原料有限公司", D(4, 15)),
                T(5, "中原化工原料有限公司", "齐鲁水泥股份有限公司", D(4, 24)),
                T(6, "齐鲁水泥股份有限公司", "燕赵建材有限公司", D(5, 8)),
                T(7, "燕赵建材有限公司", "秦川机床制造有限公司", D(5, 19)),
                T(8, "秦川机床制造有限公司", "楚天冷链物流有限公司", D(6, 2)),
                T(9, "楚天冷链物流有限公司", "吴越纺织股份有限公司", D(6, 16)),
                T(10, "吴越纺织股份有限公司", "八闽茶叶进出口有限公司", D(7, 1)),
                T(11, "八闽茶叶进出口有限公司", "洱海绿色食品有限公司", D(7, 18)),
                T(12, "洱海绿色食品有限公司", "祁连山新能源有限公司", D(8, 5))),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 14, 0);

        // S11 附条件背书，条件无效背书有效。
        yield return new SampleBill("S11", "附条件背书",
            "背书栏注\"验收合格后转让\"，依票据法第33条所附条件不具票据效力，背书连续、权利不受影响。",
            req(f("S11"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", null, false, null, true),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S12 背书日期空白，推定期前。
        yield return new SampleBill("S12", "背书日期未记载",
            "两手背书均未记载日期，依法推定为期前背书（票据法第29条），不阻断权利。",
            req(f("S12"),
                new Endorsement(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", EndorsementKind.Transfer, null),
                new Endorsement(2, "江南造船配套有限公司", "蜀道物流集团有限公司", EndorsementKind.Transfer, null)),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S13 自然人持票。
        yield return new SampleBill("S13", "自然人经背书取得",
            "企业将票据转让给自然人承包人，自然人可依法成为持票人，名称匹配不适用企业后缀规则。",
            req(f("S13"),
                T(1, "华东钢铁贸易有限公司", "王建国"),
                T(2, "王建国", "李淑芬")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S14 自然人单字差异：待补证而非自动连续。
        yield return new SampleBill("S14", "自然人名称一字之差",
            "\"王建国\"与\"王建军\"一字之差且均为自然人，系统只给待补证结论，禁止模糊放行。",
            req(f("S14"),
                T(1, "华东钢铁贸易有限公司", "王建国"),
                T(2, "王建军", "李淑芬")),
            false, HolderCapacity.NotQualified, ContinuityVerdict.NeedsEvidence, 0, 0);

        // S15 无承兑人（未承兑汇票），追索对象不含承兑人。
        yield return new SampleBill("S15", "未经承兑的汇票",
            "票面无承兑人记载，追索对象为出票人与前手背书人。",
            req(f("S15", "江北机械制造股份有限公司", "华东钢铁贸易有限公司", null),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司"),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 3, 0);

        // S16 商业承兑：出票人与承兑人为同一人，清单去重。
        yield return new SampleBill("S16", "自承自兑商业承兑汇票",
            "出票人同时为承兑人，追索清单中该主体只出现一次。",
            req(f("S16", "江北机械制造股份有限公司", "华东钢铁贸易有限公司", "江北机械制造股份有限公司"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司")),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 2, 0);

        // S17 背书日期早于出票日。
        yield return new SampleBill("S17", "背书日期早于出票日",
            "第一手背书日期早于出票日，时间逻辑矛盾，背书无效。",
            req(f("S17"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(2, 1)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司")),
            false, HolderCapacity.NotQualified, ContinuityVerdict.Broken, 0, 1);

        // S18 第一手背书人不是票面收款人。
        yield return new SampleBill("S18", "第一手背书人错位",
            "票面收款人为华东钢铁，第一手背书却由江南造船作出，起点断裂，背书不连续。",
            req(f("S18"),
                T(1, "江南造船配套有限公司", "蜀道物流集团有限公司"),
                T(2, "蜀道物流集团有限公司", "岭南电子科技股份有限公司")),
            false, HolderCapacity.NotQualified, ContinuityVerdict.Broken, 0, 1);
    }
}
