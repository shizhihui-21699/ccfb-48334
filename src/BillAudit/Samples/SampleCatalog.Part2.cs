using BillAudit.Domain;

namespace BillAudit.Samples;

/// <summary>
/// 内置票样库（下编 S19–S36）：特别背书与追索裁剪类。
/// </summary>
public static partial class SampleCatalog
{
    private static IEnumerable<SampleBill> Part2()
    {
        var f = SampleFactory.Face;
        var T = SampleFactory.T;
        var P = SampleFactory.P;
        var C = SampleFactory.C;
        var D = SampleFactory.D;
        var req = SampleFactory.Req;

        // S19 背书人"不得转让"，直接被背书人持票：记载人不免责。
        yield return new SampleBill("S19", "不得转让—直接后手持票",
            "第一手背书人记载\"不得转让\"，当前持票人即其直接被背书人，该背书人仍负追索清偿责任。",
            req(f("S19"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1), true)),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 3, 0);

        // S20 背书人"不得转让"，再后手持票：记载人免责。
        yield return new SampleBill("S20", "不得转让—再后手持票",
            "记载\"不得转让\"的背书人对其直接后手以外的持票人不承担票据责任，追索清单中应予排除（票据法第34条）。",
            req(f("S20"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1), true),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 12)),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司", D(5, 2))),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S21 出票人票面"不得转让"，票据禁止流通。
        yield return new SampleBill("S21", "出票人记载不得转让",
            "出票人在票面记载\"不得转让\"，其后所有转让背书不生票据法效力，末手持票人不能主张票据权利。",
            req(f("S21", "江北机械制造股份有限公司", "华东钢铁贸易有限公司", "渝州商业银行股份有限公司", 1000000m, true),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 12))),
            false, HolderCapacity.NotQualified, ContinuityVerdict.Broken, 0, 1);

        // S22 委托收款背书：代理人持票，可行使付款请求权。
        yield return new SampleBill("S22", "委托收款背书",
            "末手为委托收款背书，被背书人（开户行）取得收款代理权，可行使付款请求权但不享有票据所有权。",
            req(f("S22"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(5, 6)),
                C(3, "蜀道物流集团有限公司", "渝州商业银行股份有限公司高新支行", D(9, 5))),
            true, HolderCapacity.CollectionAgent, ContinuityVerdict.Continuous, 4, 0);

        // S23 质押背书：质权人持票。
        yield return new SampleBill("S23", "质押背书",
            "持票人为融资将票据质押给银行，银行依质押背书取得质权，债务人不履行时可行使票据权利优先受偿。",
            req(f("S23"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(5, 6)),
                P(3, "蜀道物流集团有限公司", "渝州商业银行股份有限公司高新支行", D(6, 8))),
            true, HolderCapacity.Pledgee, ContinuityVerdict.Continuous, 5, 0);

        // S24 到期日后转让：普通债权转让。
        yield return new SampleBill("S24", "到期日后转让",
            "第二手背书日期晚于到期日（2026-09-10），该手起仅按普通债权转让处理，被背书人无票据追索权（票据法第36条）。",
            req(f("S24"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(8, 20)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(9, 20))),
            false, HolderCapacity.OrdinaryAssignee, ContinuityVerdict.Continuous, 0, 0);

        // S25 期前流转多手、到期日后最后一手转让。
        yield return new SampleBill("S25", "长链末端到期日后转让",
            "前三手均在到期日前，末手转让发生在到期日后，末手持票人仅为普通债权受让人。",
            req(f("S25"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 2)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(5, 8)),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司", D(6, 16)),
                T(4, "岭南电子科技股份有限公司", "中原化工原料有限公司", D(9, 28))),
            false, HolderCapacity.OrdinaryAssignee, ContinuityVerdict.Continuous, 0, 0);

        // S26 质权人再转让：无效。
        yield return new SampleBill("S26", "质权人再行转让",
            "质押背书的被背书人又作转让背书，违反票据法第35条，再转让背书无效，末手持票人主体不适格。",
            req(f("S26"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1)),
                P(2, "江南造船配套有限公司", "渝州商业银行股份有限公司高新支行", D(5, 9)),
                T(3, "渝州商业银行股份有限公司高新支行", "蜀道物流集团有限公司", D(6, 3))),
            false, HolderCapacity.NotQualified, ContinuityVerdict.Broken, 0, 1);

        // S27 委托收款被背书人再转让：无效。
        yield return new SampleBill("S27", "委托收款被背书人再转让",
            "委托收款背书的被背书人仅为收款代理人，其再作转让背书依法认定无效。",
            req(f("S27"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1)),
                C(2, "江南造船配套有限公司", "渝州商业银行股份有限公司高新支行", D(9, 5)),
                T(3, "渝州商业银行股份有限公司高新支行", "蜀道物流集团有限公司", D(9, 8))),
            false, HolderCapacity.NotQualified, ContinuityVerdict.Broken, 0, 1);

        // S28 回头背书：中间背书人回持，原后手不可追。
        yield return new SampleBill("S28", "回头背书—中间背书人回持",
            "蜀道物流（第2手被背书人）于第4手再度取得票据，对其原后手岭南电子无追索权（票据法第69条）。",
            req(f("S28"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(3, 20)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 2)),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司", D(4, 20)),
                T(4, "岭南电子科技股份有限公司", "蜀道物流集团有限公司", D(5, 8))),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 4, 0);

        // S29 回头背书：出票人之外的主体在更长链条中回持。
        yield return new SampleBill("S29", "回头背书—五手链条回持",
            "江南造船（第1手被背书人）于第5手回持，仅可向出票人、承兑人及华东钢铁追索，蜀道、岭南两个原后手被排除。",
            req(f("S29"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(3, 20)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 2)),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司", D(4, 20)),
                T(4, "岭南电子科技股份有限公司", "中原化工原料有限公司", D(5, 6)),
                T(5, "中原化工原料有限公司", "江南造船配套有限公司", D(5, 26))),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 3, 0);

        // S30 回头背书：收款人回持，对所有背书人无追索权。
        yield return new SampleBill("S30", "回头背书—收款人回持",
            "票面收款人华东钢铁经一轮流转后重新取得票据，所有背书人均为其原后手，仅可向出票人与承兑人主张。",
            req(f("S30"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(3, 20)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 2)),
                T(3, "蜀道物流集团有限公司", "华东钢铁贸易有限公司", D(4, 20))),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 2, 0);

        // S31 两处"不得转让"，持票人为两个记载人的再后手。
        yield return new SampleBill("S31", "两处不得转让记载",
            "第1、2手背书人均记载\"不得转让\"，持票人为第3手被背书人，对两个记载人而言均系再后手；"
            + "两个记载人均只对各自直接后手负责，故均被排除，可追对象为出票人、承兑人与第3手背书人蜀道。",
            req(f("S31"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1), true),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 12), true),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司", D(5, 2))),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 3, 0);

        // S32 长链 + 一处名称待补证未补。
        yield return new SampleBill("S32", "长链中的名称待补证",
            "十二手长链中第6手签章与记载一字之差且未补证，连续性悬而未决，追索权暂停行使。",
            req(f("S32"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(3, 20)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(3, 28)),
                T(3, "蜀道物流集团有限公司", "岭南电子科技股份有限公司", D(4, 6)),
                T(4, "岭南电子科技股份有限公司", "中原化工原料有限公司", D(4, 15)),
                T(5, "中原化工原料有限公司", "齐鲁水泥股份有限公司", D(4, 24)),
                T(6, "齐鲁水泥股份有限公司", "燕赵建材有限公司", D(5, 8)),
                T(7, "燕赵建财有限公司", "秦川机床制造有限公司", D(5, 19)),
                T(8, "秦川机床制造有限公司", "楚天冷链物流有限公司", D(6, 2)),
                T(9, "楚天冷链物流有限公司", "吴越纺织股份有限公司", D(6, 16)),
                T(10, "吴越纺织股份有限公司", "八闽茶叶进出口有限公司", D(7, 1)),
                T(11, "八闽茶叶进出口有限公司", "洱海绿色食品有限公司", D(7, 18)),
                T(12, "洱海绿色食品有限公司", "祁连山新能源有限公司", D(8, 5))),
            false, HolderCapacity.NotQualified, ContinuityVerdict.NeedsEvidence, 0, 0);

        // S33 部分背书：金额不足票面，无效。
        yield return new SampleBill("S33", "部分金额背书",
            "票面金额100万元，第二手仅背书转让60万元，构成部分背书，依票据法第33条第2款无效。",
            req(f("S33"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 12), false, 600000m)),
            false, HolderCapacity.NotQualified, ContinuityVerdict.Broken, 0, 1);

        // S34 自然人回头背书。
        yield return new SampleBill("S34", "自然人回头背书",
            "自然人王建国受让后又经两手流转回持，对其原后手无追索权，仅可追出票人、承兑人与第一手企业背书人。",
            req(f("S34"),
                T(1, "华东钢铁贸易有限公司", "王建国", D(4, 1)),
                T(2, "王建国", "李淑芬", D(4, 16)),
                T(3, "李淑芬", "王建国", D(5, 8))),
            true, HolderCapacity.BillRightsHolder, ContinuityVerdict.Continuous, 3, 0);

        // S35 背书人"不得转让" + 委托收款末手：记载人仍被排除。
        yield return new SampleBill("S35", "不得转让后委托收款",
            "第1手背书人记载\"不得转让\"，票据经再后手转让后由末手委托银行收款；银行作为收款代理人，"
            + "同样不能向该\"不得转让\"记载人追索。",
            req(f("S35"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1), true),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(4, 12)),
                C(3, "蜀道物流集团有限公司", "渝州商业银行股份有限公司高新支行", D(9, 5))),
            true, HolderCapacity.CollectionAgent, ContinuityVerdict.Continuous, 3, 0);

        // S36 到期日后的委托收款：合法收款行为，不转为普通债权转让。
        yield return new SampleBill("S36", "到期日后委托收款",
            "到期日后的委托收款背书是正常收款安排而非票据转让，持票人（代理银行）付款请求权与追索权不受影响。",
            req(f("S36"),
                T(1, "华东钢铁贸易有限公司", "江南造船配套有限公司", D(4, 1)),
                T(2, "江南造船配套有限公司", "蜀道物流集团有限公司", D(5, 6)),
                C(3, "蜀道物流集团有限公司", "渝州商业银行股份有限公司高新支行", D(9, 15))),
            true, HolderCapacity.CollectionAgent, ContinuityVerdict.Continuous, 4, 0);
    }
}
