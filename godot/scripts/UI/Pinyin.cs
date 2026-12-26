using System;
using System.Collections.Generic;

namespace Panacea.UI;

/// <summary>How each Chinese character that the game prints is said, with its tone. Made by tools/sound/make_pinyin.py; not to be mended by hand.</summary>
public static class Pinyin
{
	private const string Table = """
		a1:阿 a5:啊 ai1:哀哎唉埃挨 ai3:矮 ai4:爱碍艾 an1:安 an4:岸按案胺 ang2:昂 ang4:盎 ao2:熬 ao4:傲奥 ba1:八叭巴笆 ba2:拔 ba3:把 ba4:罢 ba5:吧 bai2:白 bai3:摆百 bai4:拜败 ban1:扳搬斑班般 ban3:板版
		ban4:伴办半扮 bang1:帮邦 bang3:绑膀 bang4:傍棒磅 bao1:包 bao3:保堡宝 bao4:报抱 bei1:悲杯碑 bei3:北 bei4:倍备背被贝辈 ben1:奔 ben3:本苯 beng4:泵 bi1:逼 bi2:鼻 bi3:俾彼比笔 bi4:壁币必毕避闭
		bian1:编边 bian3:扁 bian4:便变辩辫遍 biao1:标 biao3:表裱 bie1:憋 bie2:别 bin1:宾 bin4:殡 bing1:兵冰 bing3:柄饼 bing4:并病 bo1:拨波玻 bo2:伯勃博箔脖膊 bo4:薄 bu3:捕补 bu4:不布步簿部 ca1:擦
		cai1:猜 cai2:才材裁 cai3:彩踩采 cai4:菜 can1:参餐 can4:掺 cang1:仓舱 cang2:藏 cao1:操 cao3:草 ce4:侧恻测 ceng2:层 ceng4:蹭 cha1:插 cha2:察查茶 cha4:差 chai1:拆 chan1:搀 chan2:缠
		chan3:铲 chang2:尝常肠 chang3:厂场 chang4:唱 chao1:抄超钞 chao2:朝潮 chao3:吵 che1:车 che3:扯 che4:撤 chen2:晨沉 chen4:衬趁 cheng1:撑称 cheng2:乘城成承程诚 cheng4:秤 chi1:吃
		chi2:持池迟 chi3:尺齿 chong1:充冲 chou1:抽 chou2:愁 chu1:出初 chu2:厨橱除 chu3:储楚 chu4:处 chuai1:揣 chuan1:穿 chuan2:传船 chuan3:喘 chuan4:串 chuang1:窗 chuang2:幢床 chui1:吹
		chui2:捶 chun1:春 chun2:唇纯 chuo1:戳 ci2:茨词辞 ci3:此 ci4:刺次 cong1:囱聪 cong2:从 cou4:凑 cu4:簇 cui1:催 cui4:脆 cun2:存 cun4:寸 cuo1:搓 cuo4:错 da1:嗒搭答 da2:沓达 da3:打
		da4:大 dai3:歹 dai4:代带待戴袋 dan1:丹单担耽 dan3:掸胆 dan4:但旦淡蛋诞 dang1:当 dang3:党挡 dang4:档 dao1:刀 dao3:岛祷 dao4:倒到道 de2:得德 de5:的 deng1:灯登 deng3:等 deng4:凳邓 di1:低嘀滴
		di2:笛迪 di3:底抵 di4:地帝弟第蒂递 dian1:掂颠 dian3:典点 dian4:垫店惦电 diao1:雕 diao4:掉调钓 die2:叠碟 ding1:丁叮盯酊钉 ding3:顶 ding4:定订 diu1:丢 dong1:东冬 dong3:懂董 dong4:冻动栋洞
		dou1:都 dou3:抖陡 dou4:豆逗 du1:督 du2:毒读 du3:堵赌 du4:度渡肚 duan1:端 duan3:短 duan4:断段 dui1:堆 dui4:对队 dun1:敦 dun4:顿 duo1:多 duo3:朵躲 e2:俄额鹅 e4:厄 en1:恩 er2:儿而
		er3:尔耳 er4:二 fa1:发 fa2:阀 fa3:法 fan1:帆番翻 fan2:凡烦 fan3:反返 fan4:犯范贩饭 fang1:坊方 fang2:妨房防 fang3:仿访 fang4:放 fei1:啡菲非 fei2:肥 fei4:废肺费 fen1:分吩纷芬 fen3:粉 fen4:份
		feng1:封蜂风 feng2:逢 feng3:讽 feng4:奉缝 fo2:佛 fou3:否 fu1:夫 fu2:伏幅弗扶服福 fu3:府 fu4:付傅副咐复妇富父腹讣负附 gai1:该 gai3:改 gai4:概盖 gan1:杆甘肝 gan3:感敢赶 gan4:干 gang1:刚钢
		gang3:港 gao1:糕高 gao3:稿 gao4:告 ge1:哥戈搁歌胳鸽 ge2:格隔 ge4:个各 gei3:给 gen1:根跟 geng4:更 gong1:供公功工恭 gong4:共 gou1:勾沟钩 gou3:狗 gou4:够购 gu1:估姑孤箍 gu3:古股谷骨 gu4:固故雇顾
		gua1:刮瓜 gua3:寡 gua4:卦挂 guai1:乖 guai3:拐 guai4:怪 guan1:关官棺观鳏 guan3:管馆 guan4:惯罐 guang1:光 guang3:广 guang4:逛 gui1:归规龟 gui4:柜贵 gun4:棍 guo1:锅 guo2:国 guo3:果裹
		guo4:过 ha1:哈 hai2:孩还 hai3:海 hai4:亥害 han2:函含寒 han3:喊罕 han4:憾汉翰 hao3:好 hao4:号耗 he1:喝 he2:何合和核河盒荷 he4:褐贺赫 hei1:黑 hen2:痕 hen3:很狠 heng1:亨哼 heng2:横 hong2:红
		hou2:喉 hou4:候厚后 hu1:乎呼忽 hu2:壶胡 hu3:虎 hu4:互户护糊 hua1:花 hua2:华 hua4:划化画话 huai2:怀 huai4:坏 huan1:欢 huan3:缓 huan4:换 huang2:皇簧黄 huang3:晃 hui1:徽恢挥灰 hui2:回
		hui3:悔 hui4:会惠汇 hun1:婚 hun2:魂 hun4:混 huo2:活 huo3:伙火 huo4:或货霍 ji1:基机激积鸡 ji2:即及吉急极级辑集 ji3:几己挤 ji4:剂季寄既济纪计记迹 jia1:佳加嘉夹家茄 jia3:假甲 jia4:价嫁架稼驾 jian1:坚尖监肩间
		jian3:减剪拣捡检简 jian4:件健建箭荐见键 jiang1:浆缰 jiang3:奖讲 jiang4:匠将糨降 jiao1:交焦胶骄 jiao3:脚角 jiao4:叫教窖 jie1:接揭街阶 jie2:截捷杰洁睫结节 jie3:姐解 jie4:介借戒界 jin1:今巾津金 jin3:尽紧谨
		jin4:劲浸近进 jing1:惊睛精经 jing3:警 jing4:净敬镜静 jiu1:揪究 jiu3:久九酒 jiu4:就救旧舅 ju1:居 ju2:局 ju3:举矩 ju4:具句巨据 juan1:捐 juan3:卷 jue2:决嚼绝觉诀 jun1:军均 ka1:咖 ka3:卡 kai1:开
		kai3:凯楷 kan1:刊堪 kan4:看 kang1:康 kang2:扛 kang4:抗 kao3:烤考 kao4:靠 ke1:柯棵瞌科颗 ke2:咳 ke3:可渴 ke4:克刻客课 ken3:肯 kong1:空 kong3:孔恐 kou3:口 kou4:扣 ku1:哭 ku3:苦 ku4:库裤
		kua1:夸 kua3:垮 kua4:挎胯跨 kuai4:块快 kuan1:宽 kuan3:款 kuang1:框筐 kui1:亏 kun3:捆 kun4:困 la1:拉 la3:喇 la4:蜡 la5:啦 lai2:来莱 lai4:赖 lan2:兰拦栏篮蓝 lan3:懒 lang2:廊
		lang3:朗 lao2:劳牢痨 lao3:老 lao4:酪 le4:乐 le5:了 lei1:勒 lei2:雷 lei4:泪类累 leng3:冷 li2:厘璃离篱黎 li3:李理礼里 li4:丽例利力历厉立粒莉蛎 lia3:俩 lian2:帘廉怜联连 lian3:脸 lian4:练链
		liang2:凉粮良 liang3:两 liang4:亮晾谅辆量 liao2:聊 liao4:料 lie3:咧 lie4:列 lin1:拎 lin2:临林淋琳邻 ling2:凌灵铃零 ling3:领 ling4:令另 liu1:溜 liu2:流留馏 liu4:六 long2:咙笼聋龙 lou2:楼
		lou3:搂 lou4:漏 lu1:噜 lu2:卢炉 lu3:鲁 lu4:录璐路露 lun2:伦轮 lun4:论 luo2:罗骡 luo4:摞洛珞络落骆 lv3:旅 lv4:律氯绿虑 ma1:妈 ma2:麻 ma3:玛码马 ma4:骂 ma5:吗嘛 mai2:埋 mai3:买 mai4:卖迈麦
		man2:瞒 man3:满 man4:慢 mang2:忙 mao1:猫 mao2:毛 mao4:冒帽貌 me5:么 mei2:枚梅没煤莓 mei3:每美 mei4:妹 men2:门 men4:闷 men5:们 meng2:檬蒙 meng3:猛 meng4:梦 mi2:弥迷 mi3:米 mi4:密秘蜜
		mian2:绵 mian3:免勉缅 mian4:面 miao2:描 miao4:妙 mie4:灭 ming2:名明 ming4:命 mo1:摸 mo2:摩磨 mo3:抹 mo4:墨末莫默 mou2:缪 mou3:某 mu2:模 mu3:亩姆拇母牡 mu4:募墓幕木牧目 n2:嗯 na2:拿
		na3:哪 na4:娜纳那 nai3:奶 nan2:南男难 nao3:恼脑 nao4:闹 ne5:呢 nei4:内 neng2:能 ni1:妮 ni2:尼 ni3:你 nian1:蔫 nian2:年 nian4:念 niang2:娘 niao3:鸟 nie1:捏 nin2:您 ning2:柠
		ning4:宁 niu2:牛 niu3:扭纽 nong2:农浓 nong4:弄 nuan3:暖 nuo2:挪 nuo4:诺 nv3:女 o1:噢 o2:哦 pa1:趴 pa2:爬 pa4:帕怕 pai1:拍 pai2:排牌 pai4:派 pan2:盘 pan4:判盼 pang2:旁 pang4:胖
		pao3:跑 pao4:泡炮 pei2:赔陪 pei4:佩配 pen1:喷 pen2:盆 peng2:朋棚 peng3:捧 peng4:碰 pi1:批披 pi2:啤皮脾 pi3:匹 pi4:屁 pian1:偏篇 pian4:片骗 piao4:漂票 pie1:撇 pin3:品 ping2:屏平瓶苹评
		po2:婆 po3:颇 po4:珀破 pou1:剖 pu1:扑 pu3:普 pu4:铺 qi1:七妻期漆 qi2:其奇旗淇骑齐 qi3:启岂起 qi4:器契气汽砌 qia1:掐 qian1:千牵签谦铅 qian2:前钱钳 qian3:浅 qian4:欠歉 qiang2:墙强 qiang3:抢
		qiang4:呛 qiao1:敲锹 qiao2:桥瞧 qiao3:巧 qiao4:俏撬窍翘 qie3:且 qie4:切 qin1:亲 qin2:琴 qing1:清轻青 qing2:情擎晴 qing3:请 qiu1:秋 qiu2:求球酋 qu1:区 qu3:取曲 qu4:去趣 quan1:圈
		quan2:全拳权泉痊醛 quan4:劝 que1:缺 que4:却确雀 qun2:群裙 ran2:然 ran3:染 rang3:嚷 rang4:让 rao2:饶 rao4:绕 re4:热 ren2:人仁 ren3:忍 ren4:任纫认 reng1:扔 reng2:仍 ri4:日 rong2:容绒荣
		rou2:柔 rou4:肉 ru2:如 ru4:入褥 ruan3:软 run4:润 ruo4:弱 sa1:撒 sa3:洒 sa4:萨 sai1:塞 sai4:赛 san1:三 san3:伞 san4:散 sang1:桑 sang3:嗓 sang4:丧 sao3:扫 se4:瑟色 sen1:森
		sha1:杀沙砂纱莎 sha3:傻 shai4:晒 shan1:山衫 shan4:善扇疝 shang1:伤商 shang3:晌 shang4:上尚 shang5:裳 shao1:捎梢烧 shao2:勺 shao3:少 shao4:哨绍 she1:赊 she2:舌 she3:舍 she4:社设
		shen1:伸深申身 shen2:什神 shen3:审 shen4:甚肾 sheng1:声生 sheng2:绳 sheng3:省 sheng4:剩圣盛 shi1:失尸师施湿狮诗 shi2:十实拾时石识食 shi3:使始 shi4:世事似士室市式是氏示誓试适释 shi5:匙 shou1:收
		shou3:守手首 shou4:受售瘦绶 shu1:书叔梳疏舒 shu2:熟 shu3:属暑署鼠 shu4:恕数术束树竖 shua1:刷 shua3:耍 shuai1:衰 shuai3:甩 shuai4:率 shuan1:拴闩 shuan4:涮 shuang1:双霜 shui2:谁 shui3:水
		shui4:睡 shun4:顺 shuo1:说 si1:丝司思撕斯私 si3:死 si4:四 song1:松 song4:宋送 sou4:嗽 su1:苏 su4:素诉 suan1:酸 suan4:算 sui1:虽 sui2:随 sui4:岁碎 sun1:孙 sun3:损 suo1:缩
		suo3:所索锁 ta1:他她它 ta3:塔 ta4:踏 tai1:胎 tai2:台抬 tai4:太泰 tan1:摊 tan2:弹谈 tan3:坦毯 tan4:探 tang1:汤蹚 tang2:堂糖 tang3:淌躺 tang4:烫趟 tao1:掏 tao2:桃 tao3:讨 tao4:套
		te4:特 teng2:疼腾 ti1:梯踢 ti2:提题 ti3:体 ti4:屉替 tian1:天添 tian2:填甜 tian3:舔 tiao1:挑 tiao2:条 tiao4:跳 tie1:贴 tie3:铁 ting1:厅听 ting2:亭停庭廷 ting3:挺 tong1:通 tong2:同铜
		tong3:桶筒统 tong4:痛 tou1:偷 tou2:投 tou4:透 tou5:头 tu1:秃 tu2:图徒 tu3:吐土 tuan2:团 tui1:推 tui3:腿 tui4:退 tun1:吞 tuo1:托拖脱 tuo2:驼 tuo3:妥 wa1:挖 wa2:娃 wa3:瓦 wa4:袜
		wai1:歪 wai4:外 wan1:弯 wan2:丸完玩顽 wan3:挽晚碗 wan4:万 wang1:汪 wang2:亡王 wang3:往枉 wang4:忘旺望 wei1:威微 wei2:围维韦 wei3:委尾 wei4:为位卫味喂未胃 wen1:温 wen2:文闻 wen3:稳 wen4:问
		wo1:窝 wo3:我 wo4:握沃 wu1:乌屋 wu2:无 wu3:五伍午捂舞鹉 wu4:务勿物误雾鹜 xi1:吸夕希息悉惜熄膝西锡 xi2:习媳席 xi3:喜洗禧 xi4:戏系细 xia1:瞎 xia2:匣霞 xia4:下吓夏 xian1:先掀酰 xian2:嫌弦闲 xian3:显险
		xian4:县现线限馅 xiang1:乡厢相箱香 xiang2:详 xiang3:响想 xiang4:像向巷橡象项 xiao1:消销 xiao3:小 xiao4:效校笑 xie1:些歇 xie2:斜胁鞋 xie3:写 xie4:泻谢 xin1:心新 xin4:信 xing1:星 xing2:行
		xing3:醒 xing4:兴姓幸杏 xiong1:凶胸 xiu1:休修 xiu4:袖 xu1:虚需须 xu3:许 xu4:序蓄 xuan1:宣 xuan2:悬 xuan3:选 xue1:削靴 xue2:学 xue3:雪 xue4:血 xun1:熏 xun2:寻循 xun4:逊 ya1:丫压押鸦
		ya2:牙 ya3:哑雅 ya4:亚娅轧 ya5:呀 yan1:淹烟 yan2:严延沿盐研言颜 yan3:演眼 yan4:咽燕验 yang1:央殃 yang2:扬洋羊阳 yang3:仰养痒 yang4:恙样烊 yao1:夭腰 yao2:摇 yao3:咬舀 yao4:药要钥 ye2:爷 ye3:也
		ye4:业叶夜页 yi1:一伊依医衣 yi2:姨疑遗 yi3:乙以已椅 yi4:义亿异意翼艺议 yi5:宜 yin1:因洇阴音 yin2:银 yin3:引瘾隐 yin4:印 ying1:婴樱英鹦鹰 ying2:营赢 ying4:应硬 yong1:佣 yong3:永泳 yong4:用
		you2:尤油游犹由邮 you3:友有 you4:佑又右幼 yu2:于余愉鱼 yu3:与羽语雨 yu4:愈狱玉豫预 yuan1:冤 yuan2:元原员园圆源缘辕 yuan3:远 yuan4:怨愿院 yue1:约 yue4:月越阅 yun1:晕 yun2:匀 yun4:运 za2:杂砸 zai1:灾
		zai4:再在 zan2:咱 zan3:攒 zan4:赞 zang4:脏葬 zao1:糟遭 zao2:凿 zao3:早澡 zao4:灶燥皂造 ze2:则泽责 zen3:怎 zeng1:曾 zha1:扎渣 zha3:眨 zha4:炸 zhai1:摘 zhai4:债 zhan1:毡沾粘詹 zhan3:盏
		zhan4:占站蘸 zhang1:张樟章 zhang3:掌涨长 zhang4:丈仗杖胀账 zhao1:招 zhao3:找 zhao4:兆召照 zhe2:折 zhe3:者 zhe4:这 zhe5:着 zhen1:斟珍真针 zhen3:枕诊 zhen4:镇阵震 zheng1:征挣睁蒸 zheng3:整
		zheng4:政正症证 zhi1:之支枝汁知织 zhi2:侄值直职 zhi3:只址指止纸 zhi4:制志智治置至致 zhong1:中忠终衷钟 zhong3:种肿 zhong4:众重 zhou1:周州 zhou3:肘 zhou4:皱 zhu1:朱猪珠诸 zhu2:烛 zhu3:主拄煮
		zhu4:住助柱注祝筑铸 zhua1:抓 zhuai1:拽 zhuan1:专砖 zhuan3:转 zhuan4:撰赚 zhuang1:庄桩装 zhuang4:壮撞 zhui1:追 zhun3:准 zhuo1:桌 zhuo2:卓琢酌 zi1:兹滋 zi3:仔紫 zi4:字渍自 zi5:子
		zong1:棕 zong3:总 zou3:走 zou4:奏 zu1:租 zu2:足 zu3:祖 zuan1:钻 zuan4:攥 zui3:嘴 zui4:最罪醉 zun1:尊 zuo2:昨 zuo3:佐左 zuo4:作做坐座
		""";
	private static Dictionary<char, string>? _by;

	public static string? Of(char c)
	{
		if (_by == null)
		{
			var by = new Dictionary<char, string>();
			foreach (var row in Table.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) { var k = row.IndexOf(':'); foreach (var ch in row.AsSpan(k + 1)) by[ch] = row[..k]; }
			_by = by;
		}
		return _by.GetValueOrDefault(c);
	}
}
