using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using InkStone.Global.Contracts.Localization;

namespace InkStone.Shared
{
public static class LocalizationService
{
    static LocalizationService()
    {
        foreach (var entry in English)
        {
            RegisterChineseCanonicalKey(entry.Key, entry.Value);
        }

        LocalizationMessages.Register();
    }

    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        ["首页"] = "Home",
        ["工坊"] = "Workshop",
        ["地图"] = "Map",
        ["仓库"] = "Warehouse",
        ["订单"] = "Orders",
        ["设置"] = "Settings",
        ["返回"] = "Back",
        ["打开"] = "Open",
        ["提交"] = "Deliver",
        ["保存"] = "Save",
        ["取消"] = "Cancel",
        ["关闭"] = "Close",
        ["继续"] = "Continue",
        ["确认"] = "Confirm",
        ["开始雕刻"] = "Start Carving",
        ["完成"] = "Complete",
        ["帮助"] = "Help",
        ["关于"] = "About",
        ["退出"] = "Exit",
        ["交付记录"] = "History",
        ["暂无记录"] = "No deliveries yet",
        ["音乐"] = "Music",
        ["音效"] = "Sound Effects",
        ["音效设置"] = "Audio",
        ["其他设置"] = "Other",
        ["语言"] = "Language",
        ["中文"] = "Chinese",
        ["英文"] = "English",
        ["简体中文"] = "Simplified Chinese",
        ["设置已保存"] = "Settings saved",
        ["选择语言"] = "Language",
        ["铜钱"] = "Coins",
        ["体力"] = "Stamina",
        ["采石"] = "Quarry",
        ["设计"] = "Design",
        ["雕刻"] = "Carving",
        ["打磨"] = "Polishing",
        ["上蜡"] = "Waxing",
        ["结算"] = "Summary",
        ["成品"] = "Finished",
        ["原石"] = "Raw Stone",
        ["加工中"] = "In Progress",
        ["全部"] = "All",
        ["暂无物品"] = "No items",
        ["当前没有可提交的订单。"] = "No available orders.",
        ["直接提交符合要求的成品端砚"] = "Deliver a finished inkstone that meets the requirements",
        ["选择订单并直接提交符合要求的成品端砚"] = "Choose an order and deliver an eligible finished inkstone",
        ["暂无符合要求的成品"] = "No eligible inkstone",
        ["要求：任意成品端砚"] = "Requirement: any finished Duan inkstone",
        ["订单标题"] = "Order",
        ["订单说明"] = "Request details",
        ["要求"] = "Requirements",
        ["奖励"] = "Reward",
        ["提交中"] = "Delivering",
        ["已完成"] = "Completed",
        ["打磨完成"] = "Polishing complete",
        ["上蜡完成"] = "Waxing complete",
        ["正在进入上蜡工序"] = "Opening waxing",
        ["正在生成成品端砚"] = "Creating finished inkstone",
        ["滑动磨具，处理当前打磨层"] = "Drag the polishing tool across the current layer",
        ["滑动蜡具，处理当前蜡层"] = "Drag the waxing tool across the current layer",
        ["滑动磨具，刮除当前打磨层"] = "Drag the polishing tool across the current layer",
        ["滑动蜡具，刮除当前蜡层"] = "Drag the waxing tool across the current layer",
        ["雕刻进程"] = "Carving",
        ["打磨进程"] = "Polishing",
        ["上蜡进程"] = "Waxing",
        ["工序：雕刻"] = "Stage: Carving",
        ["工序：打磨"] = "Stage: Polishing",
        ["工序：上蜡"] = "Stage: Waxing",
        ["缺少走线文件"] = "Missing guide path",
        ["莲华"] = "Lotus",
        ["素方"] = "Classic Rectangle",
        ["云纹"] = "Cloud Pattern",
        ["仙鹤"] = "Crane",
        ["山水"] = "Landscape",
        ["竹韵"] = "Bamboo",
        ["凡品委托"] = "Common Order",
        ["雅砚委托"] = "Elegant Order",
        ["藏家珍品"] = "Collector Order",
        ["需要一方得分在 60 至 69 的端砚。"] = "Requires a Duan inkstone scoring 60-69.",
        ["需要一方得分在 70 至 89 的端砚。"] = "Requires a Duan inkstone scoring 70-89.",
        ["需要一方得分在 90 至 100 的端砚。"] = "Requires a Duan inkstone scoring 90-100.",
        ["普通"] = "Common",
        ["良品"] = "Fine",
        ["精品"] = "Superior",
        ["珍品"] = "Treasure",
        ["绝品"] = "Masterpiece",
        ["未知"] = "Unknown",
        ["材质"] = "Material",
        ["形制"] = "Shape",
        ["品级"] = "Grade",
        ["纹样"] = "Design",
        ["评分"] = "Score",
        ["最终评价"] = "Final Rating",
        ["价值"] = "Value",
        ["名称"] = "Name",
        ["无"] = "None",
        ["未选择"] = "Not selected",
        ["请选择一块石料"] = "Select a stone",
        ["继续进行工作"] = "Continue Work",
        ["选择石头"] = "Choose Stone",
        ["体力不足"] = "Not enough stamina",
        ["存档失败"] = "Save failed",
        ["操作失败"] = "Action failed",
        ["加载中"] = "Loading",
        ["空"] = "Empty",
        ["肇庆府地图"] = "Zhaoqing Map",
        ["山 水 砚 脉 图"] = "INKSTONE VEIN MAP",
        ["西江水系"] = "Xijiang River",
        ["岭南岩脉 · 溪谷藏石"] = "Lingnan stone veins · Hidden stones in the valleys",
        ["七星岩"] = "Seven Star Crags",
        ["北岭"] = "Northern Ridge",
        ["端溪"] = "Duanxi",
        ["当前区域说明"] = "Current Region",
        ["请选择一处采石区域，查看可进入的矿坑。"] = "Select a quarry region to view its available mines.",
        ["山水有迹 · 端石有灵"] = "Follow the landscape · Discover the spirit of Duan stone",
        ["进入矿坑选择"] = "Choose a Mine",
        ["矿坑选择"] = "Mine Selection",
        ["当前区域：--"] = "Current region: --",
        ["循 岩 入 脉"] = "FOLLOW THE VEIN",
        ["矿坑"] = "Mine",
        ["点击查看矿层"] = "Tap to inspect",
        ["请选择一个矿坑，查看端石矿层简介。"] = "Select a mine to view its Duan stone layers.",
        ["循岩脉而行 · 择一坑探石"] = "Follow the vein · Choose a mine to prospect",
        ["砚"] = "INK",
        ["知道了"] = "Got It",
        ["请选择一件物品。"] = "Select an item.",
        ["成品砚"] = "Finished Inkstones",
        ["在制砚"] = "In Progress",
        ["原石 / 0 件"] = "Raw Stone / 0",
        ["在制砚 / 0 件"] = "In Progress / 0",
        ["成品砚 / 0 件"] = "Finished / 0",
        ["石材：--"] = "Material: --",
        ["纹样：--"] = "Design: --",
        ["设计 --    雕刻 --\n打磨 --    上蜡 --"] = "Design --    Carving --\nPolishing --    Waxing --",
        ["设计 --    雕刻 -- / 打磨 --    上蜡 --"] = "Design --    Carving -- / Polishing --    Waxing --",
        ["最终评价：--\n总分：--/100    价值：--"] = "Final rating: --\nTotal: --/100    Value: --",
        ["最终评价：-- / 总分：--/100    价值：--"] = "Final rating: -- / Total: --/100    Value: --",
        ["原石：--"] = "Raw stone: --",
        ["结算完成，正在入库"] = "Complete. Moving to warehouse.",
        ["端溪采石场"] = "Duanxi Quarry",
        ["已开放的端石采集地点。"] = "An open quarry for collecting Duan stone.",
        ["端石"] = "Duan Stone",
        ["莲华纹长方端砚。"] = "A rectangular Duan inkstone with a lotus design.",
        ["云纹长方端砚。"] = "A rectangular Duan inkstone with a cloud design.",
        ["松鹤"] = "Pine and Crane",
        ["松鹤纹长方端砚。"] = "A rectangular Duan inkstone with a pine-and-crane design.",
        ["山水纹长方端砚。"] = "A rectangular Duan inkstone with a landscape design.",
        ["竹纹"] = "Bamboo",
        ["竹纹长方端砚。"] = "A rectangular Duan inkstone with a bamboo design.",
        ["端溪原石"] = "Duanxi Raw Stone",
        ["长方形"] = "Rectangle",
        ["矩形"] = "Rectangle",
        ["普通石"] = "Common Stone",
        ["良质石"] = "Fine Stone",
        ["上质石"] = "Superior Stone",
        ["珍稀石"] = "Rare Stone",
        ["极品石"] = "Supreme Stone",
        ["端溪 · 老坑"] = "Duanxi · Old Pit",
        ["端砚原石"] = "Duan Inkstone Raw Stone",
        ["老坑石质细腻、纹理稳定，适合制作端砚。"] = "Old-pit stone has a fine, stable grain ideal for Duan inkstones.",
        ["原石，尚未开始设计"] = "Raw stone · Design not started",
        ["点击中间石块采石"] = "Tap the center stone to quarry",
        ["开采完成 · 已获得原石"] = "Quarrying complete · Raw stone obtained",
        ["点击中间石块继续采石"] = "Tap the center stone to continue",
        ["本轮尚未获得原石。\n完成开采后可查看原石信息。"] = "No raw stone has been obtained this round.\nComplete quarrying to view its details.",
        ["开始新一轮开采？\n当前原石请先通过“设计”或“进入仓库”提交到正式流程。"] = "Start a new quarrying round?\nSend the current stone to Design or the Warehouse first.",
        ["已开始新一轮开采。\n新的原石只会在进度首次达到 100% 时抽取。"] = "A new quarrying round has started.\nA new stone is drawn when progress first reaches 100%.",
        ["请选择与当前原石匹配的设计稿。"] = "Choose a design that matches the current stone.",
        ["已浏览上一张设计稿。"] = "Previous design.",
        ["已浏览下一张设计稿。"] = "Next design.",
        ["雕刻工序已经完成，无需再选择工具。"] = "Carving is complete. No tool selection is needed.",
        ["阶段 1 只能使用轮廓刻刀。"] = "Stage 1 requires the outline carving tool.",
        ["阶段 2 只能使用细节刻刀。"] = "Stage 2 requires the detail carving tool.",
        ["请先选择当前阶段的雕刻工具。"] = "Select the carving tool for this stage first.",
        ["阶段 2：沿内部细节曲线雕刻。"] = "Stage 2: carve along the inner detail curves.",
        ["雕刻 1 完成，请使用雕刻工具 2 处理细节。"] = "Carving stage 1 complete. Use tool 2 for the details.",
        ["雕刻工序完成。"] = "Carving complete.",
        ["阶段 1：沿外轮廓曲线雕刻。"] = "Stage 1: carve along the outer contour.",
        ["确认入库"] = "Confirm Storage",
        ["进入采石"] = "Enter Quarry",
        ["请选择矿坑"] = "Select a Mine",
        ["不限"] = "Any",
        ["状态：可用"] = "Status: Available",
        ["待设计"] = "Awaiting Design",
        ["待结算"] = "Awaiting Completion",
        ["集市"] = "Market",
        ["砚台"] = "Inkstones",
        ["工具"] = "Tools",
        ["原石交易尚未开放。"] = "Raw stone trading is not available yet.",
        ["工具交易尚未开放。"] = "Tool trading is not available yet.",
        ["出售"] = "Sell",
        ["仓库暂无可出售的端砚。"] = "No finished inkstones are available to sell.",
        ["已选中"] = "Selected",
        ["选择"] = "Select",
        ["确认出售"] = "Confirm Sale"
    };

    // Scenes should store Chinese localization keys. This reverse table keeps an
    // accidental English key from leaking into the Chinese presentation.
    private static readonly Dictionary<string, string> ChineseByEnglish = new(StringComparer.Ordinal)
    {
        ["Return"] = "返回"
    };


    public static event Action<GameLanguage> LanguageChanged
    {
        add => LanguageState.Changed += value;
        remove => LanguageState.Changed -= value;
    }

    public static GameLanguage CurrentLanguage => LanguageState.Current;

    public static void SetLanguage(GameLanguage language)
    {
        LanguageState.Set(language);
    }

    public static string Format(string key, params object[] arguments)
    {
        var template = Translate(key ?? string.Empty);
        if (arguments == null || arguments.Length == 0) return template;
        var values = new object[arguments.Length];
        for (var index = 0; index < arguments.Length; index++)
            values[index] = arguments[index] is string text ? Translate(text) : arguments[index];
        return string.Format(CultureInfo.InvariantCulture, template, values);
    }

    public static void Register(string chinese, string english)
    {
        if (string.IsNullOrEmpty(chinese)) return;
        English[chinese] = english;
        RegisterChineseCanonicalKey(chinese, english);
    }

    public static string Translate(string source)
    {
        if (string.IsNullOrEmpty(source)) return source;
        if (CurrentLanguage == GameLanguage.ChineseSimplified)
        {
            return ChineseByEnglish.TryGetValue(source, out var chinese) ? chinese : source;
        }
        if (English.TryGetValue(source, out var exact))
            return exact;

        var layerMatch = Regex.Match(source, @"^第\s*(\d+)\s*/\s*(\d+)\s*层$");
        if (layerMatch.Success)
            return $"Layer {layerMatch.Groups[1].Value} / {layerMatch.Groups[2].Value}";

        var activeLayerMatch = Regex.Match(source,
            @"^第\s*(\d+)\s*/\s*(\d+)\s*层\s*[·]\s*当前层\s*(\d+)%$");
        if (activeLayerMatch.Success)
            return $"Layer {activeLayerMatch.Groups[1].Value} / {activeLayerMatch.Groups[2].Value} · Current layer {activeLayerMatch.Groups[3].Value}%";

        var overallProgressMatch = Regex.Match(source, @"^总进度\s*(\d+)%$");
        if (overallProgressMatch.Success)
            return $"Overall progress {overallProgressMatch.Groups[1].Value}%";

        var designPageMatch = Regex.Match(source, @"^第\s*(\d+)\s*/\s*(\d+)\s*张$");
        if (designPageMatch.Success)
            return $"Design {designPageMatch.Groups[1].Value} / {designPageMatch.Groups[2].Value}";

        var rewardMatch = Regex.Match(source, @"^奖励\s*(\d+)\s*铜钱$");
        if (rewardMatch.Success)
            return $"Reward {rewardMatch.Groups[1].Value} coins";

        var availabilityMatch = Regex.Match(source, @"^仓库可交付\s*(\d+)\s*件$");
        if (availabilityMatch.Success)
            return $"{availabilityMatch.Groups[1].Value} eligible in warehouse";

        var mineOrdinalMatch = Regex.Match(source, @"^矿脉\s*·\s*(\d+)$");
        if (mineOrdinalMatch.Success)
            return $"Vein · {mineOrdinalMatch.Groups[1].Value}";

        var inventoryTabMatch = Regex.Match(source, @"^(原石|在制砚|成品砚)\s*(?:/|\r?\n)\s*(\d+)\s*件$");
        if (inventoryTabMatch.Success)
        {
            var category = inventoryTabMatch.Groups[1].Value switch
            {
                "原石" => "Raw Stone",
                "在制砚" => "In Progress",
                _ => "Finished"
            };
            return $"{category} / {inventoryTabMatch.Groups[2].Value}";
        }

        return LocalizationMessages.TranslateLegacy(source);
    }

    private static void RegisterChineseCanonicalKey(string chinese, string english)
    {
        if (string.IsNullOrEmpty(chinese) || string.IsNullOrEmpty(english) || ChineseByEnglish.ContainsKey(english))
        {
            return;
        }

        ChineseByEnglish.Add(english, chinese);
    }
}
}
