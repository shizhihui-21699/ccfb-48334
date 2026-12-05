using BillAudit.Domain;

namespace BillAudit.Services;

/// <summary>
/// 背书人签章名称与前手被背书人记载名称的同一性判定。
/// <para>
/// 判定策略（依据票据法第31条"背书连续"的形式审查要求，结合柜面实操口径制定，
/// 属于本行风控自定尺度，可在本类集中调整）：
/// <list type="number">
/// <item>完全一致 → <see cref="LinkMatch.Exact"/>。</item>
/// <item>经规范化（繁简转换、全半角、括号、空白）后一致 → <see cref="LinkMatch.Normalized"/>，认定连续。</item>
/// <item>仅企业组织形式后缀不同（"有限责任公司/有限公司"、"股份有限公司/股份公司"互换）→ <see cref="LinkMatch.SuffixEquivalent"/>，按同一主体认定连续。</item>
/// <item>规范化后 Levenshtein 距离恰为 1（单字错别字、漏字、多字）且主体类别相同 → <see cref="LinkMatch.FuzzyNeedsEvidence"/>，不自动认定连续，须人工核实或取得情况说明/工商证明，凭名称确认表补证。</item>
/// <item>其余情形 → <see cref="LinkMatch.Mismatch"/>，背书不连续。</item>
/// </list>
/// 企业与自然人（名称不含组织形式后缀）之间一律不得作模糊同一认定。
/// </para>
/// </summary>
public static class NameMatcher
{
    /// <summary>
    /// 票据/企业名称中高频繁体字 → 简体字映射（覆盖票样用字，可按本行字库扩充）。
    /// </summary>
    private static readonly Dictionary<char, char> TraditionalToSimplified = new()
    {
        ['東'] = '东', ['業'] = '业', ['貿'] = '贸', ['國'] = '国', ['華'] = '华',
        ['銀'] = '银', ['電'] = '电', ['機'] = '机', ['製'] = '制', ['實'] = '实',
        ['團'] = '团', ['鋼'] = '钢', ['鐵'] = '铁', ['築'] = '筑', ['農'] = '农',
        ['產'] = '产', ['發'] = '发', ['運'] = '运', ['輸'] = '输', ['達'] = '达',
        ['興'] = '兴', ['恆'] = '恒', ['偉'] = '伟', ['龍'] = '龙', ['鳳'] = '凤',
        ['陽'] = '阳', ['陰'] = '阴', ['萬'] = '万', ['億'] = '亿', ['潤'] = '润',
        ['澤'] = '泽', ['濤'] = '涛', ['鴻'] = '鸿', ['廣'] = '广', ['州'] = '州',
        ['聯'] = '联', ['合'] = '合', ['資'] = '资', ['訊'] = '讯', ['誠'] = '诚',
        ['信'] = '信', ['遠'] = '远', ['見'] = '见', ['證'] = '证', ['財'] = '财',
        ['務'] = '务', ['經'] = '经', ['濟'] = '济', ['貿'] = '贸', ['網'] = '网',
        ['絡'] = '络', ['數'] = '数', ['據'] = '据', ['環'] = '环', ['保'] = '保',
        ['設'] = '设', ['備'] = '备', ['廠'] = '厂', ['場'] = '场', ['礦'] = '矿',
        ['醫'] = '医', ['藥'] = '药', ['園'] = '园', ['藝'] = '艺', ['紡'] = '纺',
        ['織'] = '织', ['服'] = '服', ['飾'] = '饰', ['綠'] = '绿', ['色'] = '色',
        ['能'] = '能', ['源'] = '源', ['汽'] = '汽', ['車'] = '车', ['零'] = '零',
        ['售'] = '售', ['總'] = '总', ['分'] = '分', ['責'] = '责', ['任'] = '任',
        ['股'] = '股', ['份'] = '份', ['限'] = '限', ['司'] = '司'
    };

    /// <summary>
    /// 互为等价的企业组织形式后缀（长后缀在前，匹配时优先剥离长后缀）。
    /// </summary>
    private static readonly string[] CompanySuffixes =
    [
        "股份有限公司",
        "有限责任公司",
        "股份公司",
        "有限公司"
    ];

    /// <summary>同组后缀视为同一主体的不同记载。</summary>
    private static readonly (string A, string B)[] EquivalentSuffixPairs =
    [
        ("有限责任公司", "有限公司"),
        ("股份有限公司", "股份公司")
    ];

    /// <summary>判断规范化后的名称是否为企业主体（带组织形式后缀）。</summary>
    public static bool IsCompanyName(string normalized) =>
        CompanySuffixes.Any(normalized.EndsWith);

    /// <summary>
    /// 名称规范化：NFKC 兼容性分解（全角→半角等）、繁简转换、统一括号、删除全部空白。
    /// </summary>
    public static string Normalize(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var s = raw.Normalize(System.Text.NormalizationForm.FormKC);
        var chars = new char[s.Length];
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            c = TraditionalToSimplified.TryGetValue(c, out var simple) ? simple : c;
            c = c switch
            {
                '（' => '(',
                '）' => ')',
                '【' => '(',
                '】' => ')',
                '[' => '(',
                ']' => ')',
                _ when char.IsWhiteSpace(c) => '\0',
                _ => c
            };
            if (c != '\0')
            {
                chars[i] = c;
            }
        }

        return new string(chars.Where(c => c != '\0').ToArray());
    }

    /// <summary>剥离企业组织形式后缀，返回核心字号；不带后缀的名称原样返回。</summary>
    public static string StripSuffix(string normalized)
    {
        foreach (var suffix in CompanySuffixes)
        {
            if (normalized.EndsWith(suffix, StringComparison.Ordinal))
            {
                return normalized[..^suffix.Length];
            }
        }

        return normalized;
    }

    /// <summary>两个名称的同一性判定。</summary>
    public static LinkMatch Match(string? expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrWhiteSpace(actual))
        {
            return LinkMatch.Mismatch;
        }

        if (string.Equals(expected, actual, StringComparison.Ordinal))
        {
            return LinkMatch.Exact;
        }

        var a = Normalize(expected);
        var b = Normalize(actual);
        if (a == b)
        {
            return LinkMatch.Normalized;
        }

        if (TrySuffixEquivalent(a, b, out var suffixMatch) && suffixMatch)
        {
            return LinkMatch.SuffixEquivalent;
        }

        // 企业与自然人之间不得模糊认定；同类主体且仅一字之差的，留待人工补证。
        var sameEntityClass = IsCompanyName(a) == IsCompanyName(b);
        if (sameEntityClass && Levenshtein(a, b) == 1)
        {
            return LinkMatch.FuzzyNeedsEvidence;
        }

        return LinkMatch.Mismatch;
    }

    private static bool TrySuffixEquivalent(string a, string b, out bool equivalent)
    {
        equivalent = false;
        var suffixA = CompanySuffixes.FirstOrDefault(a.EndsWith);
        var suffixB = CompanySuffixes.FirstOrDefault(b.EndsWith);
        if (suffixA is null || suffixB is null || suffixA == suffixB)
        {
            return false;
        }

        var coreA = a[..^suffixA.Length];
        var coreB = b[..^suffixB.Length];
        if (coreA != coreB)
        {
            return false;
        }

        equivalent = EquivalentSuffixPairs.Any(p =>
            (p.A == suffixA && p.B == suffixB) || (p.A == suffixB && p.B == suffixA));
        return true;
    }

    /// <summary>Levenshtein 编辑距离（名称通常不超过几十个字，动态规划即可）。</summary>
    public static int Levenshtein(string a, string b)
    {
        var prev = new int[b.Length + 1];
        var curr = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            prev[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            curr[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                curr[j] = Math.Min(
                    Math.Min(curr[j - 1] + 1, prev[j] + 1),
                    prev[j - 1] + cost);
            }

            (prev, curr) = (curr, prev);
        }

        return prev[b.Length];
    }
}
