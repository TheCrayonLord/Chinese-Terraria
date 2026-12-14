using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>
/// Characters that are easy to mistake for one another, for the question that asks which way of writing a word
/// is the right one. Each entry is a character followed by its look-alikes: 石右后古 means 石 can be confused
/// with 右, 后 and 古. The look-alikes are all common characters, so the game's font can draw them.
/// </summary>
public static class LookAlikes
{
    private const string Table =
        "土士干工 石右后古 木本未禾 水永冰泳 大太天夫 人入八个 日目白旧 月用朋甩 刀力刃万 鸟乌岛鸭 买卖头 金全会合 银很根跟 铁钱钛铣 矿扩旷广 " +
        "挖控按 打订灯钉 拉垃啦位 挂桂佳洼 扔仍奶扬 把吧爸巴 抓爪孤瓜 摸模膜漠 插播括活 搭塔答嗒 摘滴嘀商 捡检险脸 杀条杂朵 放访防房 做故估 " +
        "砍欣吹炊 采菜彩踩 吃乞气吆 喝渴褐竭 钓钩约的 骑椅奇崎 坐座巫丛 穿牙窄突 戴载栽裁 问间闻闪 烧浇绕晓 炼练冻拣 煮者著暑 织识职积 砌切彻沏 " +
        "割害瞎辖 点店占站 铺捕辅浦 立位泣粒 装妆状壮 画田甲申 种钟冲肿 树村材对 草早章莫 花化华货 鱼鲁角 虫中虹虾 蛇它驼舵 猪诸猜储 狗拘够苟 " +
        "猫描苗锚 狼浪娘粮 狮师筛帅 马妈吗码 牛午生年 龙尤龟宠 龟电龙奄 兔免晚勉 山出仙击 火灭灰炎 云去会运 雨两雪需 雪雷霜雨 风凤凡冈 夜液衣依 " +
        "黑里默 亮高京亭 死列外歹 你称尔 我找戏 们门问闷 了子丁于 子了于字 吗妈码马 吧把爸巴 的白约钓 不下卜木 下不上 二三工土 三二王工 十千干土 " +
        "七匕也毛 九丸几力 六大穴亢 四匹西回 五丑互王 百白自 千干于午 两雨丙而 零雷霜需 八人入儿 个介仑人 块快决缺 根很银跟 条杀务各 只兄口尺 " +
        "颗棵课踝 瓶并拼饼 枚牧放故 朵杂朱染 张帐涨长 件伴牛 顶项须顺 棵颗课果 扇扁肩房 盏盗盖盒 支友反技 片斤户 双又叉友 位立泣住 匹四区巨 " +
        "辆两俩轮 本木未体 面而百西 副福幅富 台合古治 碗豌腕宛 门闪问间 床庆库麻 桌卓桨果 椅骑倚奇 灯打订钉 箱相厢想 炉护沪妒 书专为节 剑创刻剧 " +
        "弓己弗 箭前剪煎 斧爷父釜 锤垂睡捶 镐搞稿高 墙蔷培啬 砖传转专 沙少纱抄 泥尼呢妮 冰水永泳 铜同洞桐 锡踢惕赐 铅沿船铝 钨乌钙坞 宝室主玉 " +
        "币巾布市 药约芍哟 酒洒西酉 汤场扬杨 肉内丙囚 果里课棵 苹平萍评 菇姑估茹 瓜爪瓢孤 向问尚同 商摘滴高 护沪炉妒 老考孝者 师帅狮筛 尸户尺尹 " +
        "眼眠很限 魔摩磨麻 鬼兔魂卑 蝠幅福副 蜂峰锋逢 蜜密蛮窑 蛛珠株诛 蜘知智痴 海每悔梅 洞同铜桐 林木材 地他池她 界介价芥 家豪嫁稼 学字觉举 " +
        "想相箱湘 欢砍饮吹 会合全云 回四田因 睡垂锤唾 开井升并 用甩月同 进井近 破坡波被 碎醉萃粹 毁段殴毅 炸作昨诈 爆暴瀑曝 红江虹工 黄共莫寅 " +
        "蓝篮监滥 绿录缘碌 紫柴此些 青清情请 长张片帐 小少水尘 旧归日旦 身射谢躬 心必沁芯 手毛丰才 毛手毫笔 头买实斗 血皿而面 骨滑猾肯 皮波坡披 " +
        "神伸绅祖 王玉主五 皇星里呈 星生皇醒 光先兴尖 明朋阴盟 暗音晴昭 阳阴阵际 空穴控突 比北此化 对树时村 别另拐 在存再左 再在冉两 可司何句 " +
        "生牛主星 活话括阔 清青情请 理埋里哩 球求救珠 珠蛛株殊 车东军年 东车乐冻 西四酉洒 军车浑挥 船铅沿般 城诚成盛 文又交丈 教孝数救 物勿吻场 " +
        "食良很浪 馆管官棺 官宫管馆 香秀季 美关羊姜 母每毋海 妇扫归妈 孩该核咳 医匹区匠 匠匹医斤 工土干王 公分么松 松公讼颂 行竹往衍 角鱼用甬 " +
        "贝见页贞 虾吓虫蚌 蛙娃洼哇 蝶碟谍喋 碟蝶谍喋 鸭鸦鸽鸡 鸦鸭鸥鸡 鹅鸥鹃哦 鹰鹿鸭膺 鹿鹰底庇 狱欲狂狄 魂鬼魄槐 幽函凶山 巨臣匹区 元无云 " +
        "平苹干半 幸辛羊宰 旗棋期欺 帽冒幅 鞋靴鞍娃 靴鞋鞭勒 甲申由田 盔盒盗盖 盗盔盏盘 贼赋贱贴 链连莲涟 钥钢钓钩 匙是题提 钟种冲肿 钢刚岗纲 " +
        "钻站占粘 钩钓构沟 锅祸涡蜗 锯据居剧 镜境竟镑 镖漂飘 锭定淀绽 桶捅涌通 杆竿汗肝 板饭扳返 架驾贺加 笼龙拢聋 网冈同 绳蝇纯 布市币巾 " +
        "丝经纠兹 纪记妃起 法去洁 巫坐丛座 圣怪至坚 怪圣径轻 妖沃跃袄 仙山他仁 邪那雅牙 素毒索麦 腐府俯腑 疗了辽 治台抬冶 疾痴族 捷睫建 敏繁每梅 " +
        "潜替赞浅 浴沿谷俗 油由抽柚 漆膝添淋 染朵柒梁 灰火炭厌 尘尖尔小 烛独浊触 烬尽进近 焰陷馅阎 熔容榕 岩岸炭 岗钢纲 坑抗吭 坛坏坎云 墓幕慕暮 " +
        "墨默里 壁璧避臂 壳壶亮完 复夏履腹 始抬治姑 存在荐仔 孢抱泡饱 寡宾寨 巢果集 弹单蝉惮 影景彰晾 徒徙陡走 怒努恕奴 愤喷坟 战站占戟 料科抖 " +
        "旅族旋派 旋旅族施 晶品昌唱 机几肌饥 杜社肚牡 枪抢沧创 桃挑逃跳 梳疏流硫 棒捧奉俸 槽糟遭曹 樱婴缨鹦 橡像象豫 檀擅坛颤 椰耶挪哪 榴留溜馏 " +
        "沌纯吨炖 洋样羊详 派旅脉 液夜掖腋 混昆棍馄 渔鱼鲁油 漠模摸膜 爬把吧巴 牌碑啤脾 牢宰牵牟 状壮装妆 独烛浊触 环坏怀杯 珍诊趁疹 瓢飘漂 " +
        "疑凝拟碍 短豆逗矩 砂纱秒 砧站钻粘 秃秀季委 秘泌必 税说脱悦 穴六空突 竿杆竹芋 精情清睛 缝逢蜂峰 缸肛杠江 罐灌观权 羽习翔朋 翔祥详羽 " +
        "者著老考 胶较校郊 胸脑凶汹 脑恼胸瑙 脸捡险检 腿退褪腮 芒茫忙亡 苏办芬苦 荧莹营 萤莹营 萝罗箩逻 落洛络骆 葡匍蒲 萄陶淘掏 蔓慢漫曼 " +
        "蕉焦礁瞧 蚁议仪义 蛾鹅饿俄 蜗锅涡祸 蜡腊猎借 蝎竭喝渴 蟹解懈 裁栽载戴 觉学举党 诅组阻祖 诞延蜒 败贩则贱 蹄啼缔 轨轧轮软 运云远连 道首通 " +
        "里理埋黑 闪门问间 除徐途涂 陨损员 雕雅碉调 革草苹勒 领岭铃冷 驯训川顺 鲨鲁鲤 鲈炉庐鲤 鸥欧殴呕 乃及仍奶 之乏芝亡 亡之忘芒 企止金全 " +
        "伊尹伙依 体休本伴 像象橡豫 冠寇寂完 凝疑冷凌 凳登橙瞪 刺剌策利 务各条冬 化花比代 升开井并 原源愿厚 发友反拨 史吏更央 吊吕呆另 吞吴吾吝 " +
        "吸级极及 命合令舍 哥歌可司 啤牌碑脾 坠队堕附 型刑形开 妆状壮装 姆母拇每 丑五互王 专传转书 丛从坐巫 世也甘 主王玉住 营宫管萤 菠波玻坡 " +
        "玻波菠坡 璃离漓篱 珊册删 瑚湖糊蝴 琥虎唬彪 珀柏泊拍 蝴糊湖瑚 螃旁傍榜 猩星醒腥 太大犬天 天夫无大 夫天失大 入人八久 后石右反 力刀万方 " +
        "乌鸟马鸣 卖买实读 ";

    private static readonly Dictionary<char, string> ByCharacter =
        Table.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToDictionary(e => e[0], e => e.Substring(1));

    /// <summary>Every entry: the character and its look-alikes.</summary>
    public static IEnumerable<KeyValuePair<char, string>> All => ByCharacter;

    public static string For(char character) => ByCharacter.TryGetValue(character, out string? alikes) ? alikes : "";

    /// <summary>The word written wrongly in every way the table allows: one character swapped for a look-alike.</summary>
    public static List<string> Miswritten(string hanzi)
    {
        var results = new List<string>();
        for (int i = 0; i < hanzi.Length; i++)
        {
            foreach (char alike in For(hanzi[i]))
                results.Add(hanzi.Substring(0, i) + alike + hanzi.Substring(i + 1));
        }
        return results;
    }
}
