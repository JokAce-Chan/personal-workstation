using PersonalWorkstation.ViewModels;

namespace PersonalWorkstation.Views;

/// <summary>
/// 根据模块与标签创建对应的页面。已实现的返回真实页面，其余返回占位说明页。
/// 标签页与阶段划分以《界面设计验收.html》为准，内容取自《初版PRD.md》第 5 章。
/// </summary>
public static class ViewFactory
{
    public static object Create(NavItem item, SubTab tab)
    {
        return tab.Key switch
        {
            "home-overview" => new HomeView(),
            "plan-tasks" => new PlanTasksView(),
            "plan-calendar" => new PlanCalendarView(),
            "course-timetable" => new CourseTimetableView(),
            "course-homework" => new CourseHomeworkView(),
            "course-exam" => new CourseExamView(),
            "project-board" => new ProjectBoardView(),
            "project-team" => new ProjectTeamView(),
            "project-snippets" => new ProjectSnippetsView(),
            "project-notes" => new ProjectNotesView(),
            "algo-problems" => new AlgoProblemsView(),
            "algo-topics" => new AlgoTopicsView(),
            "algo-review" => new AlgoReviewView(),
            "career-companies" => new CareerCompaniesView(),
            "career-applications" => new CareerApplicationsView(),
            "career-interviews" => new CareerInterviewsView(),
            "career-offers" => new CareerOffersView(),
            "contest-races" => new ContestRacesView(),
            "contest-certs" => new ContestCertsView(),
            "blog-schedule" => new BlogScheduleView(),
            "blog-ideas" => new BlogIdeasView(),
            "blog-review" => new BlogReviewView(),
            "blog-platforms" => new BlogPlatformsView(),
            "fitness-week" => new FitnessWeekView(),
            "fitness-sessions" => new FitnessSessionsView(),
            "fitness-body" => new FitnessBodyView(),
            "fitness-goals" => new FitnessGoalsView(),
            "diet-today" => new DietTodayView(),
            "diet-foods" => new DietFoodsView(),
            "diet-trend" => new DietTrendView(),
            "ent-collection" => new EntCollectionView(),
            "ent-sessions" => new EntSessionsView(),
            "ent-stats" => new EntStatsView(),
            _ => item.Key switch
            {
                "settings" => new SettingsView { Section = tab.Key },
                _ => CreatePlaceholder(tab.Key),
            },
        };
    }

    private static PlaceholderView CreatePlaceholder(string tabKey)
    {
        var text = Describe(tabKey);
        return new PlaceholderView
        {
            Heading = text.Title,
            Stage = text.Stage,
            Note = text.Note,
            Bullets = text.Bullets,
        };
    }

    private sealed record TabText(string Title, string Stage, string Note, List<string> Bullets);

    private static TabText Describe(string tabKey) => tabKey switch
    {
        // ── 首页总览 ────────────────────────────────────────────────────
        "home-overview" => new("今日总览", "计划在 M2 阶段实现",
            "打开程序第一眼看到的地方：今天要做什么、有什么要跟进、各模块的关键摘要。",
            new List<string>
            {
                "今日计划卡片：直接勾选完成，显示完成进度",
                "快速备忘：随手记一句话，置顶常用内容",
                "课程 DDL 提醒：3 天内到期的作业与实验（红色标记）",
                "考试倒计时：最近的考试与复习进度",
                "投递跟进：下一步动作到期或逾期的投递记录",
                "刷题打卡：今日刷题数与待复习题数",
                "健身打卡：显示今天该练什么，一键打卡",
                "饮食进度：今日热量环形进度与营养素进度条",
            }),

        // ── 今日计划 ────────────────────────────────────────────────────
        "plan-tasks" => new("任务清单", "计划在 M2 阶段实现",
            "当天要做的事，按优先级排好，做完打勾，做不完顺延到明天。",
            new List<string>
            {
                "日期切换：前一天 / 今天 / 后一天，可补录历史",
                "任务项：优先级色条、标题、模块标签、拖动排序",
                "行内操作：双击改名、勾选完成、顺延到明天、复制、删除",
                "底部操作：把未完成项批量顺延到明天",
                "一键把「课程与作业」里临近的 DDL 拉进当天清单",
            }),

        "plan-calendar" => new("月历与完成率", "计划在 M2 阶段实现",
            "用月历回看每天的任务分布，用完成率看自己最近有没有掉链子。",
            new List<string>
            {
                "小月历：有任务的日期标圆点，点一天跳到那天的清单",
                "近 7 天完成率柱状图（自绘，不引第三方图表库）",
                "本月统计：任务总数、完成数、平均完成率",
            }),

        // ── 课程与作业 ──────────────────────────────────────────────────
        "course-timetable" => new("课程表", "计划在 M3 阶段实现",
            "一周的课按星期 × 节次排开，停课调课一眼看得出来。",
            new List<string>
            {
                "课程字段：名称、教师、教室、学分、周次范围、单双周、颜色标签、学期",
                "周视图课表格子：星期 × 节次 → 课程，支持多节课连排",
                "可标记停课与调课（如「调至周三 5-6 节」）",
                "按学期切换，课程与课表一起增删改",
            }),

        "course-homework" => new("作业与实验", "计划在 M3 阶段实现",
            "有哪些作业要交、什么时候截止、交到哪一步了。",
            new List<string>
            {
                "字段：标题、所属课程、类型（作业 / 实验 / 课程设计 / 报告）",
                "布置日期、截止时间、状态、得分、备注",
                "状态流转：未开始 / 进行中 / 待提交 / 已提交 / 已批改",
                "截止时间临近高亮，逾期标红",
                "按课程分组、按状态筛选，可把一条 DDL 加入今日计划",
            }),

        "course-exam" => new("考试与复习", "计划在 M3 阶段实现",
            "考试时间和形式，以及每门课要复习的知识点清单。",
            new List<string>
            {
                "考试字段：课程、考试时间、地点、形式（闭卷 / 开卷 / 机考 / 大作业）",
                "考试倒计时，临近自动提醒",
                "复习清单：所属课程、知识点条目、是否已掌握",
                "勾选复习条目，按课程汇总掌握进度",
            }),

        // ── 项目实战 ────────────────────────────────────────────────────
        "project-board" => new("项目与待办", "计划在 M3 阶段实现",
            "左边是项目列表，右边是该项目的待办、缺陷、里程碑和会议纪要。",
            new List<string>
            {
                "项目字段：名称、类型（课程设计 / 小组作业 / 个人 / 开源）、描述、状态、技术栈、仓库地址、起止时间、截止日期",
                "待办项：类型（需求 / 开发 / 缺陷 / 文档 / 想法）、优先级、负责人、状态",
                "里程碑：需求评审 / 概要设计 / 编码完成 / 测试 / 验收，可勾选完成",
                "会议纪要：日期、参与人、结论、待办；结论可一键转成项目待办",
                "项目进度按「已完成待办 ÷ 全部待办」自动计算",
            }),

        "project-team" => new("团队协作", "计划在 M3 阶段实现",
            "组里有谁、各自负责什么，以及每个人手上压了多少活。",
            new List<string>
            {
                "成员字段：姓名、学号、角色（组长 / 前端 / 后端 / 测试 / 文档）、联系方式",
                "按成员查看待办负载，避免活都堆在一个人身上",
                "把待办指派给成员，支持按人筛选",
                "明确边界：只做分工与记录，不做即时通讯",
            }),

        "project-snippets" => new("代码片段", "计划在 M3 阶段实现",
            "随手存下来的代码片段，用的时候一键复制走。",
            new List<string>
            {
                "片段字段：所属项目（可空）、标题、语言、代码正文、说明、标签",
                "代码用等宽字体显示，保留缩进",
                "一键复制到剪贴板",
                "可以按项目归档，也可以是不属于任何项目的公共片段",
            }),

        "project-notes" => new("技术笔记", "计划在 M3 阶段实现",
            "每个项目的技术决定、踩坑记录和待验证的想法。",
            new List<string>
            {
                "字段：所属项目或技术栈、标题、多行正文、标签",
                "按项目分组查看，正文保留换行",
                "适合记：技术选型理由、环境配置、待验证方案",
            }),

        // ── 刷题算法 ────────────────────────────────────────────────────
        "algo-problems" => new("题目记录", "计划在 M4 阶段实现",
            "做过的每道题都留个痕迹：什么平台、什么难度、当时怎么想的。",
            new List<string>
            {
                "字段：平台（LeetCode / 洛谷 / 牛客 / Codeforces）、题号、标题、难度、标签、日期",
                "状态：未做 / 已通过 / 需复习 / 放弃",
                "耗时、提交次数、思路与关键代码要点",
                "按平台 / 难度 / 标签筛选，状态可一键勾选",
            }),

        "algo-topics" => new("专题进度", "计划在 M4 阶段实现",
            "数组、链表、动态规划……每个专题刷了多少、掌握了多少。",
            new List<string>
            {
                "专题字段：名称、目标题数、已刷题数、掌握度",
                "已刷题数从题目记录里自动统计，不手工维护两处",
                "掌握度进度条，一眼看出哪个专题还欠火候",
            }),

        "algo-review" => new("错题本", "计划在 M4 阶段实现",
            "做错的题按遗忘节奏回来找你，做对了才放行。",
            new List<string>
            {
                "由状态为「需复习」的题目自动汇聚，不单独维护一份数据",
                "显示题目、复习次数、最近一次结果、下次复习日期",
                "复习节奏按 1 / 3 / 7 / 30 天推进",
                "再次做对后标记「已掌握」并移出错题本",
            }),

        // ── 实习求职 ────────────────────────────────────────────────────
        "career-companies" => new("目标公司", "计划在 M4 阶段实现",
            "想去的公司先列出来，行业、岗位、地点、招聘时间线都记上。",
            new List<string>
            {
                "字段：公司名、行业、岗位方向、工作地点、优先级、招聘时间线、备注",
                "状态：待了解 / 已投递 / 笔试中 / 面试中 / 已结束",
                "按优先级与招聘时间线排序，临近截止自动提醒",
                "右侧详情：关联的投递记录与面试记录",
            }),

        "career-applications" => new("投递记录", "计划在 M4 阶段实现",
            "投了哪家、走什么渠道、用的哪版简历、下一步该干什么。",
            new List<string>
            {
                "字段：公司、岗位、渠道（官网 / 内推 / BOSS / 牛客 / 实习僧）、投递日期、所用简历版本",
                "状态：已投递 / 待笔试 / 笔试中 / 面试中 / 已发 Offer / 感谢信",
                "下一步动作与截止时间，到期与逾期高亮",
                "表格 / 看板两种视图切换",
            }),

        "career-interviews" => new("面试记录", "计划在 M4 阶段实现",
            "每一轮面试问了什么、怎么答的、哪里答砸了。",
            new List<string>
            {
                "字段：公司、岗位、轮次、日期、形式（电话 / 视频 / 现场）、面试官",
                "问题清单：技术题、项目追问、HR 问题",
                "回答要点与复盘：答得好的、答砸的、要补的知识点",
                "结果与下一轮时间",
            }),

        "career-offers" => new("Offer 对比", "计划在 M4 阶段实现",
            "几份 Offer 摆在一起比，别凭感觉做决定。",
            new List<string>
            {
                "字段：公司、岗位、薪资（日薪 / 月薪）、城市、转正机会、福利、到岗时间、答复截止日期",
                "状态：考虑中 / 已接受 / 已拒绝",
                "多份 Offer 按维度并列对比",
                "明确边界：只做记录与对比，不爬招聘网站、不自动投递、不生成简历",
            }),

        // ── 竞赛与证书 ──────────────────────────────────────────────────
        "contest-races" => new("竞赛记录", "计划在 M5 阶段实现",
            "报名了哪些比赛、什么时候比、组队情况、最后拿了什么成绩。",
            new List<string>
            {
                "字段：竞赛名、级别（校赛 / 省赛 / 国赛 / 国际）、类型（算法 / 建模 / 创新 / 应用）",
                "报名时间、比赛时间、组队成员、指导教师",
                "状态：备赛中 / 已参赛 / 已出成绩；成绩与奖项",
                "备赛笔记多行记录，按时间线排列，临近报名自动提醒",
            }),

        "contest-certs" => new("证书与考试", "计划在 M5 阶段实现",
            "要考哪些证、什么时候考、考过了没有、证书编号是多少。",
            new List<string>
            {
                "字段：名称、类别、报名时间、考试时间、考点",
                "状态：待报名 / 已报名 / 已考 / 已通过 / 未通过",
                "成绩、证书编号、有效期、证书文件路径（只做记录）",
                "按时间线排列，临近报名自动提醒",
            }),

        // ── 技术输出 ────────────────────────────────────────────────────
        "blog-schedule" => new("内容排期", "计划在 M5 阶段实现",
            "哪天发什么、发到哪个平台、发完之后表现如何。",
            new List<string>
            {
                "字段：标题、平台（可多选）、状态（想法 / 草稿 / 待发布 / 已发布 / 放弃）",
                "计划日期、实际发布日期、大纲与正文、配套代码仓库、素材清单",
                "发布后手动填写：阅读、点赞、收藏、评论、转载",
                "视图切换：表格 / 按状态看板；按平台与状态筛选",
            }),

        "blog-ideas" => new("灵感池", "计划在 M5 阶段实现",
            "突然想到的选题先扔进来，别丢。",
            new List<string>
            {
                "快速捕获框：输入回车即保存",
                "卡片流展示，带标签（源码分析 / 算法 / 踩坑 / 工具）与时间",
                "一键转为内容，标题自动带过去",
                "想不出东西的时候翻一翻",
            }),

        "blog-review" => new("数据复盘", "计划在 M5 阶段实现",
            "哪篇内容表现好、为什么好，用一句话记下来。",
            new List<string>
            {
                "本月统计：发布篇数、总阅读、平均阅读、最高阅读",
                "近 8 周发布数与阅读量柱状图",
                "所有内容的数据明细表，可按任意列排序",
                "每篇内容的复盘备注汇总",
            }),

        "blog-platforms" => new("平台管理", "计划在 M5 阶段实现",
            "维护你发内容的平台清单，用于所有下拉和筛选。",
            new List<string>
            {
                "平台增删改（例如：CSDN、掘金、知乎、GitHub、个人博客）",
                "修改名称会同步到已有内容",
                "明确边界：不自动抓取任何平台数据，全部手动录入",
            }),

        // ── 健身计划 ────────────────────────────────────────────────────
        "fitness-week" => new("本周安排", "计划在 M6 阶段实现",
            "周一练什么、周二练什么，先安排明白，练的时候照做。",
            new List<string>
            {
                "7 天纵向卡片，每天可写标题（如「上肢推」「休息」）",
                "每天的动作清单：动作名、组数、次数、重量提示",
                "复制到其他天，复用同一套安排",
                "休息日显示为浅色",
            }),

        "fitness-sessions" => new("训练记录", "计划在 M6 阶段实现",
            "实际练了什么：每个动作做了几组、每组多少次、多重。",
            new List<string>
            {
                "开始打卡：按今天计划预填动作，逐组打勾并填实际重量",
                "记录：日期、标题、时长、身体感受、备注",
                "左侧记录列表 + 右侧当次详情",
                "本周训练次数统计，对照每周目标",
            }),

        "fitness-body" => new("身体数据", "计划在 M6 阶段实现",
            "体重和围度的变化曲线，看长期趋势而不是某一天的数字。",
            new List<string>
            {
                "记录：体重、体脂、腰围、胸围、臂围、大腿围",
                "体重折线图（自绘）",
                "与 7 天前 / 30 天前对比",
                "距离目标体重还差多少",
            }),

        "fitness-goals" => new("目标", "计划在 M6 阶段实现",
            "目标体重和每周训练次数，首页会引用这里的设置。",
            new List<string>
            {
                "目标体重、每周训练次数、备注",
                "本周达标进度（如 2/3 次）",
                "目标体重与最新体重之差",
            }),

        // ── 饮食计划 ────────────────────────────────────────────────────
        "diet-today" => new("今日记录", "计划在 M6 阶段实现",
            "今天吃了什么，热量和蛋白质够不够。",
            new List<string>
            {
                "四餐分区：早餐 / 午餐 / 晚餐 / 加餐",
                "从自己的食物库选食物 + 填份量，热量与营养素自动算",
                "顶部汇总：热量环形进度 + 蛋白 / 碳水 / 脂肪进度条",
                "饮水记录：+250ml / -250ml",
                "日期切换，可补录昨天",
            }),

        "diet-foods" => new("食物库", "计划在 M6 阶段实现",
            "自己常吃的东西，营养值自己填——不联网查库。",
            new List<string>
            {
                "字段：名称、单位（100克 / 1个 / 1勺）、热量、蛋白、碳水、脂肪",
                "标记常用，选择食物时排在前面",
                "随时增删改，改完立即生效",
            }),

        "diet-trend" => new("趋势与目标", "计划在 M6 阶段实现",
            "两周的热量和蛋白走势，以及每天的目标设定。",
            new List<string>
            {
                "近 14 天热量柱状 + 蛋白折线",
                "目标设置：热量、蛋白、碳水、脂肪、饮水",
                "每周达标天数统计",
            }),

        // ── 游戏娱乐 ────────────────────────────────────────────────────
        "ent-collection" => new("收藏库", "计划在 M7 阶段实现",
            "游戏、电影、剧集、书：想玩的、在玩的、通关的、弃掉的。",
            new List<string>
            {
                "看板视图：想玩 / 在玩 / 已通关 / 弃坑，可拖动换列",
                "字段：标题、类型、平台、评分（0-10）、备注、开始与完成日期",
                "想玩清单里直接写价格，当愿望单用",
                "按类型筛选（游戏 / 电影 / 剧集 / 书）",
            }),

        "ent-sessions" => new("时长记录", "计划在 M7 阶段实现",
            "玩了多久、看了多久，随手记一下。",
            new List<string>
            {
                "记录：日期、条目、分钟数、备注",
                "快捷按钮 +30 分钟，方便随手记",
                "按时间倒序的列表",
            }),

        "ent-stats" => new("统计", "计划在 M7 阶段实现",
            "本周、本月花了多少时间在娱乐上，心里有个数。",
            new List<string>
            {
                "本周 / 本月总时长",
                "按类型（游戏 / 影视 / 书）的时长分布",
                "在玩与想玩数量",
                "不做复杂报表",
            }),

        _ => new("（待实现）", "计划后续阶段实现", "这个页面还没有开始做。", new List<string>()),
    };
}
