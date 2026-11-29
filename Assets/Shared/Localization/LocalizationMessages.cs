using System;
using System.Text.RegularExpressions;

namespace InkStone.Shared
{
    internal static class LocalizationMessages
    {
        public static void Register()
        {
            var entries = new (string Chinese, string English)[]
            {
                ("震动", "Haptics"),
                ("肇庆府 · 端石有灵", "Zhaoqing · Home of Duan Stone"),
                ("体力 {0}/{1} · 银两 {2}", "Stamina {0}/{1} · Silver {2}"),
                ("出售 {0}\n{1} · 获得 {2} 银两", "Sell {0}\n{1} · Receive {2} silver"),
                ("{0} 银两", "{0} silver"),
                ("选石", "Choose Stone"), ("进入设计", "Design"), ("继续加工", "Continue Work"),
                ("查看成品", "View Inkstone"), ("银两", "Silver"), ("条形", "Bar"),
                ("端溪方砚原石", "Duanxi Rectangular Stone"), ("端溪条砚原石", "Duanxi Bar Stone"),
                ("栖鸟砚", "Perching Bird"), ("流川砚", "Flowing River"), ("清篁砚", "Bamboo Grove"),
                ("玄兽砚", "Mystic Beast"), ("疏梅砚", "Plum Blossom"), ("古璧砚", "Ancient Jade"),
                ("岚壑砚", "Misty Valley"), ("玄麟砚", "Mystic Qilin"), ("素心砚", "Pure Heart"),
                ("栖鸟纹方砚。", "A rectangular inkstone with a perching-bird design."),
                ("流川纹方砚。", "A rectangular inkstone with a flowing-river design."),
                ("清篁纹方砚。", "A rectangular inkstone with a bamboo design."),
                ("玄兽纹方砚。", "A rectangular inkstone with a mythical-beast design."),
                ("疏梅纹方砚。", "A rectangular inkstone with a plum-blossom design."),
                ("古璧纹条砚。", "A bar inkstone with an ancient-jade design."),
                ("岚壑纹条砚。", "A bar inkstone with a misty-valley design."),
                ("玄麟纹条砚。", "A bar inkstone with a mythical-qilin design."),
                ("疏梅纹条砚。", "A bar inkstone with a plum-blossom design."),
                ("素心纹条砚。", "A plain, understated bar inkstone."),
                ("第 {0} / {1} 层  ·  当前层 {2}%", "Layer {0} / {1} · Current layer {2}%"),
                ("总进度 {0}%", "Overall progress {0}%"), ("进度 {0}%", "Progress {0}%"),
                ("准度 {0}", "Accuracy {0}"), ("基础分 {0}", "Base score {0}"),
                ("{0}\n{1}\n石料：{2} · {3} · {4}", "{0}\n{1}\nStone: {2} · {3} · {4}"),
                ("评价：{0}", "Rating: {0}"), ("价值：{0} 银两", "Value: {0} silver"),
                ("材质：{0} · {1}\n纹样：{2}", "Material: {0} · {1}\nDesign: {2}"),
                ("奖励 {0} 银两", "+{0} silver"),
                ("仓库可交付 {0} 件", "{0} eligible in warehouse"),
                ("{0} 件", "{0}"),
                ("仓库可交付 {0} 件\n匹配：{1} · {2}分", "Eligible: {0}\n{1} · {2}"),
                ("匹配：{0} · {1}分", "Match: {0} · {1} points"),
                ("要求：总分至少 {0}", "Minimum score: {0}"),
                ("需要一方得分至少 60 的端砚。", "Requires a finished inkstone scoring at least 60."),
                ("需要一方得分至少 70 的端砚。", "Requires a finished inkstone scoring at least 70."),
                ("需要一方得分至少 90 的端砚。", "Requires a finished inkstone scoring at least 90."),
                ("打磨资源缺失", "Polishing assets missing"), ("上蜡资源缺失", "Waxing assets missing"),
                ("雕刻资源缺失", "Carving assets missing"), ("无法开始", "Cannot start"),
                ("体力已满。", "Stamina is full."), ("银两不足。", "Not enough silver."),
                ("银两不足，无法购买体力。", "Not enough silver to buy stamina."),
                ("花费{0}银两，恢复{1}点体力？", "Spend {0} silver to restore {1} stamina?"),
                ("正在恢复体力...", "Restoring stamina..."), ("体力已恢复。", "Stamina restored."),
                ("体力购买失败，请重试。", "Stamina purchase failed. Please retry."),
                ("体力购买未保存，已恢复原状态。请重试。", "Purchase not saved. Your silver and stamina were restored. Please retry."),
                ("成品已保存，正在打开仓库", "Inkstone saved. Opening warehouse."),
                ("订单已完成，奖励已到账。", "Order delivered. Reward received."),
                ("仓库中没有符合要求的成品端砚。", "No eligible finished inkstone in the warehouse."),
                ("订单已不存在，请刷新后重试。", "This order no longer exists. Please refresh."),
                ("请选择肇庆府的一处采石地点，查看石材与体力消耗。", "Select a quarry to view its stone and stamina cost."),
                ("选择地点", "Select Location"), ("暂不可进入", "Unavailable"),
                ("麻子坑", "Mazi Pit"), ("坑仔岩", "Kengzai Quarry"),
                ("麻子坑是端砚传统名坑之一。此处为游戏化采石场景。", "Mazi Pit is a traditional Duan inkstone quarry. This is a game interpretation."),
                ("坑仔岩是端砚传统名坑之一。此处为游戏化采石场景。", "Kengzai is a traditional Duan inkstone quarry. This is a game interpretation."),
                ("石材：{0}　体力：{1}", "Stone: {0}   Stamina: {1}"),
                ("{0}\n石材：{1} · 体力消耗：{2}", "{0}\nStone: {1} · Stamina cost: {2}"),
                ("{0}：{1}", "{0}: {1}"),
                ("原石\n{0} 件", "Raw Stone\n{0}"),
                ("在制砚\n{0} 件", "In Progress\n{0}"),
                ("成品砚\n{0} 件", "Finished\n{0}"),
                ("仓库没有可选择的原石。", "No raw stones in the warehouse."),
                ("请选择一块原石。", "Select a raw stone."),
                ("本轮采石未完成。", "This quarry round is incomplete."),
                ("奖励已入库，但存档写入失败。请重试保存。", "Rewards received, but saving failed. Please retry."),
                ("存档仍未写入，请重试。", "Saving failed. Please retry."),
                ("交付失败", "Delivery failed"), ("操作失败", "Action failed"),
                ("体力不足，无法开采。", "Not enough stamina to quarry."),
                ("前往选料", "Choose Stone"), ("力度 {0}%", "Force {0}%")
                ,("请先保存采石奖励。", "Save your quarry rewards first.")
                ,("仓库中暂无可选原石。", "No raw stones in the warehouse.")
                ,("选石轨道未绑定。", "Stone carousel is not configured.")
                ,("原石资源缺失：{0}", "Missing raw stone sprite: {0}")
                ,("端砚", "Duan Inkstone")
                ,("评价：--", "Rating: --")
                ,("价值：--", "Value: --")
                ,("材质：--\n纹样：--", "Material: --\nDesign: --")
                ,("出售  0 铜钱", "Sell  0 coins")
                ,("已选择地点：{0}", "Selected quarry: {0}")
                ,("体力不足：进入需要 {0} 点体力", "Requires {0} stamina")
                ,("石材：{0} · {1}", "Stone: {0} · {1}")
                ,("纹样：{0}", "Design: {0}")
                ,("设计 {0}    雕刻 {1}\n打磨 {2}    上蜡 {3}", "Design {0}    Carving {1}\nPolishing {2}    Waxing {3}")
                ,("最终评价：{0}\n总分：{1}/100    价值：{2}", "Rating: {0}\nScore: {1}/100    Value: {2}")
                ,("出售 {0} 银两", "Sell for {0} silver")
                ,("{0}\n{1} · {2} · {3}/100\n+{4} 银两 · {5}", "{0}\n{1} · {2} · {3}/100\n+{4} silver · {5}")
                ,("{0}\n{1} 件", "{0}\n{1}")
                ,("石材：{0}", "Stone: {0}")
            };
            foreach (var entry in entries) LocalizationService.Register(entry.Chinese, entry.English);
        }

        // Anchored legacy formats are supported without rewriting substrings of rendered text.
        public static string TranslateLegacy(string source)
        {
            var patterns = new (string Pattern, string Format)[]
            {
                (@"^当前石头：(.+)$", "Current stone: {0}"),
                (@"^当前矿坑：(.+)$", "Current mine: {0}"),
                (@"^本次开采 \+(\d+)%$", "Quarry progress +{0}%"),
                (@"^品级：(.+) \| 最低评分：(.+)$", "Grade: {0} | Minimum score: {1}"),
                (@"^设计：(.+)$", "Design: {0}"),
                (@"^工序：(.+)$", "Stage: {0}"),
                (@"^已选择：(.+) · (.+) · (\d+)/100$", "Selected: {0} · {1} · {2}/100"),
                (@"^体力 (\d+)/(\d+)$", "Stamina {0}/{1}"),
                (@"^出售 (.+)\n(.+) · 获得 (\d+) 铜钱$", "Sell {0}\n{1} · Receive {2} coins"),
                (@"^基础分 (\d+)$", "Base score {0}"),
                (@"^力度 (\d+)%$", "Force {0}%"),
                (@"^进度 (\d+)%(?:    准度 (\d+))?$", "Progress {0}%   Accuracy {1}"),
                (@"^花费(\d+)银两，恢复(\d+)点体力？$", "Spend {0} silver to restore {1} stamina?"),
                (@"^需要一方得分至少 (\d+) 的端砚。$", "Requires a finished inkstone scoring at least {0}.")
            };
            foreach (var entry in patterns)
            {
                var match = Regex.Match(source, entry.Pattern);
                if (!match.Success) continue;
                var arguments = new object[match.Groups.Count - 1];
                for (var index = 1; index < match.Groups.Count; index++)
                    arguments[index - 1] = LocalizationService.Translate(match.Groups[index].Value);
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, entry.Format, arguments);
            }
            return source;
        }
    }
}
