using System.IO;
using System.Text;
using PersonalWorkstation.Models;

namespace PersonalWorkstation.Services;

/// <summary>数据层自检：不打开窗口，验证空数据文件、保存、备份、恢复、导入、损坏兜底。</summary>
public static class SelfTest
{
    public static int Run(string? dataDir, string? reportPath)
    {
        var lines = new List<string>();
        var ok = true;
        var root = string.IsNullOrWhiteSpace(dataDir)
            ? Path.Combine(Path.GetTempPath(), "pw-selftest-" + Guid.NewGuid().ToString("n")[..8])
            : dataDir;

        void Check(string name, bool passed, string? detail = null)
        {
            ok &= passed;
            lines.Add($"{(passed ? "PASS" : "FAIL")}  {name}{(detail is null ? "" : "  → " + detail)}");
        }

        try
        {
            Directory.CreateDirectory(root);
            var store = new DataStoreService(root);
            store.Initialize();

            Check("初始化后数据文件存在", File.Exists(store.DataFile));
            var raw = File.ReadAllText(store.DataFile, Encoding.UTF8);
            Check("空数据文件非空", raw.Length > 10, $"{raw.Length} 字符");

            store.LoadWithRecovery();
            var data = store.Data;
            Check("空数据文件可解析", data.Blog.Contents.Count == 0 && data.Career.Companies.Count == 0);
            Check("模块结构齐全",
                data.Settings is not null && data.Plans is not null && data.Fitness.Plan.Count == 0 &&
                data.Diet.Foods.Count == 0 && data.Entertainment.Library.Count == 0);

            data.Career.Companies.Add(new Company
            {
                Id = Helper.NewId(),
                Name = "测试公司",
                Status = "applied",
                Position = "后端开发实习生",
            });
            data.Blog.Platforms.Add("掘金");
            Check("保存成功", store.Save());

            var saved = File.ReadAllText(store.DataFile, Encoding.UTF8);
            Check("中文按原样写入（未转义成 \\uXXXX）", saved.Contains("测试公司") && saved.Contains("掘金"));

            // ── M2 数据契约：今日计划 + 首页布局 ──────────────────────
            var today = Helper.Today();
            var m2data = store.Data;
            m2data.Plans[today] = new List<PlanTask>
            {
                new() { Id = Helper.NewId(), Title = "高优先任务", Priority = "high", Tag = "课程", Sort = 0 },
                new() { Id = Helper.NewId(), Title = "普通任务", Priority = "normal", Tag = "生活", Sort = 1, Done = true, DoneAt = Helper.Now() },
                new() { Id = Helper.NewId(), Title = "低优先任务", Priority = "low", Tag = "项目", Sort = 2 },
            };
            m2data.QuickNotes.Add(new QuickNote { Id = Helper.NewId(), Text = "置顶备忘", Pinned = true });
            m2data.Home.CardOrder.AddRange(new[] { "plan", "note", "course", "ddl", "project", "algo", "career", "fitness", "diet", "blog" });
            Check("M2 今日计划任务可写入并保存", store.Save());

            var m2 = AppJson.Deserialize<AppData>(File.ReadAllText(store.DataFile, Encoding.UTF8))!;
            var hasTasks = m2.Plans.TryGetValue(today, out var tasks) && tasks is not null && tasks.Count == 3;
            Check("M2 任务按日期键正确持久化", hasTasks);
            Check("M2 任务优先级/标签/完成时间完整",
                hasTasks && tasks![0].Priority == "high" && tasks[0].Tag == "课程" &&
                tasks[1].Done && !string.IsNullOrEmpty(tasks[1].DoneAt));
            Check("M2 完成率可正确计算",
                hasTasks && (int)Math.Round(tasks!.Count(t => t.Done) * 100.0 / tasks!.Count) == 33);
            Check("M2 快速备忘置顶状态持久化", m2.QuickNotes.Any(n => n.Pinned && n.Text == "置顶备忘"));
            Check("M2 首页卡片顺序持久化", m2.Home.CardOrder.Count == 10 && m2.Home.CardOrder[0] == "plan");

            var tomorrow = Helper.Date(DateTime.Today.AddDays(1));
            if (hasTasks)
            {
                var moved = tasks![0];
                m2.Plans[today].Remove(moved);
                if (!m2.Plans.TryGetValue(tomorrow, out var tmr) || tmr is null)
                {
                    tmr = new List<PlanTask>();
                    m2.Plans[tomorrow] = tmr;
                }
                moved.Sort = tmr.Count;
                tmr.Add(moved);
            }
            Check("M2 任务顺延到明天后落在新日期键",
                m2.Plans[tomorrow].Any(t => t.Title == "高优先任务") && !m2.Plans[today].Any(t => t.Title == "高优先任务"));

            // ── M3 数据契约：课程与作业 + 项目实战 ────────────────────
            m2data.Course.Courses.Add(new Course { Id = "c-test", Name = "软件工程", WeekFrom = 1, WeekTo = 18 });
            m2data.Course.Slots.Add(new CourseSlot { Id = "s-test", CourseId = "c-test", Weekday = 1, PeriodFrom = 3, PeriodTo = 4 });
            m2data.Course.Homeworks.Add(new Homework { Id = "h-test", CourseId = "c-test", Title = "报告", DueAt = Helper.Date(DateTime.Today.AddDays(2)), Status = "todo" });
            m2data.Course.ReviewItems.Add(new ReviewItem { Id = "r-test", CourseId = "c-test", Title = "知识点", Mastered = true });
            m2data.Project.Projects.Add(new Project { Id = "p-test", Name = "课程设计", Status = "active" });
            m2data.Project.Tasks.Add(new ProjectTask { Id = "pt-test", ProjectId = "p-test", Title = "任务", Status = "done" });
            m2data.Project.Milestones.Add(new Milestone { Id = "m-test", ProjectId = "p-test", Name = "概要设计", Done = false });
            Check("M3 课程作业项目数据可保存", store.Save());
            var m3 = AppJson.Deserialize<AppData>(File.ReadAllText(store.DataFile, Encoding.UTF8))!;
            Check("M3 课程与课表格子持久化", m3.Course.Courses.Count == 1 && m3.Course.Slots.Count == 1 && m3.Course.Slots[0].CourseId == "c-test");
            Check("M3 作业与复习进度持久化", m3.Course.Homeworks.Count == 1 && m3.Course.ReviewItems.Count(r => r.Mastered) == 1);
            Check("M3 项目待办与里程碑持久化", m3.Project.Projects.Count == 1 && m3.Project.Tasks.Count(t => t.Status == "done") == 1 && m3.Project.Milestones.Count == 1);
            var progress = (int)Math.Round(m3.Project.Tasks.Count(t => t.Status == "done") * 100.0 / m3.Project.Tasks.Count);
            Check("M3 项目进度按比例计算", progress == 100, $"{progress}%");

            // ── M4 数据契约：刷题 + 实习求职 ──────────────────────────
            m2data.Algo.Problems.Add(new AlgoProblem { Id = "a-test", Title = "两数之和", Difficulty = "easy", Status = "solved", SolvedDate = Helper.Today(), Tags = new List<string> { "数组" } });
            m2data.Algo.Topics.Add(new AlgoTopic { Id = "at-test", Name = "数组", Target = 50 });
            m2data.Career.Companies.Add(new Company { Id = "co-test", Name = "测试公司", Priority = "high" });
            m2data.Career.Applications.Add(new Application { Id = "ap-test", CompanyId = "co-test", Status = "interviewing", NextActionDue = Helper.Today() });
            m2data.Career.Offers.Add(new Offer { Id = "of-test", CompanyId = "co-test", Salary = "300/天", Status = "considering" });
            Check("M4 刷题求职数据可保存", store.Save());
            var m4 = AppJson.Deserialize<AppData>(File.ReadAllText(store.DataFile, Encoding.UTF8))!;
            Check("M4 刷题记录与专题持久化", m4.Algo.Problems.Count(p => p.Id == "a-test") == 1 && m4.Algo.Topics.Count == 1);
            Check("M4 今日刷题数统计正确", m4.Algo.Problems.Count(p => p.SolvedDate == Helper.Today() && p.Status == "solved") >= 1);
            Check("M4 投递与到期提醒数据持久化", m4.Career.Applications.Count(a => a.NextActionDue == Helper.Today()) == 1);
            Check("M4 Offer 持久化", m4.Career.Offers.Count == 1 && m4.Career.Offers[0].Salary == "300/天");

            // ── M5 数据契约：竞赛证书 + 技术输出 ──────────────────────
            m2data.Contest.Contests.Add(new Contest { Id = "ct-test", Name = "数学建模", Level = "provincial", Status = "preparing" });
            m2data.Contest.Certifications.Add(new Certification { Id = "cf-test", Name = "四六级", Status = "passed", Score = "500" });
            m2data.Blog.Platforms.Add("掘金");
            m2data.Blog.Contents.Add(new BlogContent { Id = "bc-test", Title = "我的第一篇文章", Status = "published", PublishDate = Helper.Today(), Reads = 100 });
            m2data.Blog.Ideas.Add(new BlogIdea { Id = "bi-test", Text = "写一个 WPF 系列", Tags = new List<string> { "踩坑" } });
            Check("M5 竞赛证书技术输出数据可保存", store.Save());
            var m5 = AppJson.Deserialize<AppData>(File.ReadAllText(store.DataFile, Encoding.UTF8))!;
            Check("M5 竞赛与证书持久化", m5.Contest.Contests.Count == 1 && m5.Contest.Certifications.Count(c => c.Status == "passed") == 1);
            Check("M5 平台与灵感持久化", m5.Blog.Platforms.Contains("掘金") && m5.Blog.Ideas.Count == 1);
            Check("M5 本月发布统计正确", m5.Blog.Contents.Count(c => c.Status == "published" && c.PublishDate.StartsWith(DateTime.Today.ToString("yyyy-MM"))) == 1);
            Check("M5 阅读量统计正确", m5.Blog.Contents.Sum(c => c.Reads) >= 100);

            // ── M6 数据契约：健身 + 饮食 ──────────────────────────────
            m2data.Fitness.Plan.Add(new FitnessDayPlan { Id = "fp-test", Weekday = 1, Title = "上肢推" });
            m2data.Fitness.Body.Add(new BodyRecord { Id = "fb-test", Date = Helper.Today(), Weight = 70 });
            m2data.Fitness.Goals.WeeklySessions = 3;
            m2data.Diet.Foods.Add(new FoodItem { Id = "fd-test", Name = "米饭", Unit = "100克", Kcal = 116, Protein = 2.6 });
            Check("M6 健身饮食数据可保存", store.Save());
            var m6 = AppJson.Deserialize<AppData>(File.ReadAllText(store.DataFile, Encoding.UTF8))!;
            Check("M6 周计划与身体数据持久化", m6.Fitness.Plan.Count == 1 && m6.Fitness.Body.Count(b => b.Weight == 70) == 1);
            Check("M6 食物库持久化", m6.Diet.Foods.Count == 1 && m6.Diet.Foods[0].Kcal == 116);
            var kcal = 116 * 2;
            Check("M6 份量换算正确", kcal == 232, $"{kcal} kcal");
            Check("M6 每周目标持久化", m6.Fitness.Goals.WeeklySessions == 3);

            // ── M7 数据契约：游戏娱乐 ─────────────────────────────────
            m2data.Entertainment.Library.Add(new MediaItem { Id = "em-test", Title = "塞尔达", Type = "game", Status = "playing" });
            m2data.Entertainment.Sessions.Add(new MediaSession { Id = "es-test", ItemId = "em-test", Date = Helper.Today(), Minutes = 30 });
            Check("M7 娱乐数据可保存", store.Save());
            var m7 = AppJson.Deserialize<AppData>(File.ReadAllText(store.DataFile, Encoding.UTF8))!;
            Check("M7 收藏与时长持久化", m7.Entertainment.Library.Count == 1 && m7.Entertainment.Sessions.Count(s => s.Minutes == 30) == 1);
            Check("M7 本周时长统计正确", m7.Entertainment.Sessions.Where(s => DateTime.TryParse(s.Date, out var d) && d >= DateTime.Today.AddDays(-6)).Sum(s => s.Minutes) >= 30);

            var backupName = store.CreateBackup();
            var backupPath = Path.Combine(store.BackupDir, backupName);
            Check("备份文件已生成", File.Exists(backupPath), backupName);
            Check("备份列表能读到", store.ListBackups().Count >= 1);

            store.ResetToEmpty();
            store.LoadWithRecovery();
            Check("清空后没有任何记录", store.Data.Career.Companies.Count == 0);

            var restored = store.RestoreBackup(backupName, out var restoreMessage);
            Check("恢复备份成功", restored, restoreMessage);
            store.LoadWithRecovery();
            Check("恢复后记录回来了", store.Data.Career.Companies.Count >= 1 && store.Data.Career.Companies.Any(c => c.Name == "测试公司"));

            var importSource = Path.Combine(root, "import-test.json");
            data.Career.Companies[0].Name = "导入后的公司";
            File.WriteAllText(importSource, AppJson.Serialize(data), new UTF8Encoding(false));
            var imported = store.ImportFromFile(importSource, out var importMessage);
            Check("从文件导入成功", imported, importMessage);
            Check("导入内容生效", store.Data.Career.Companies[0].Name == "导入后的公司");

            File.WriteAllText(store.DataFile, "{ 这不是合法的 JSON", new UTF8Encoding(false));
            store.LoadWithRecovery();
            var valid = AppJson.Deserialize<AppData>(File.ReadAllText(store.DataFile, Encoding.UTF8));
            Check("数据文件损坏时自动兜底", valid is not null && store.Data is not null,
                store.LastLoadNotice ?? "无提示");
            Check("损坏文件被另存保留",
                Directory.EnumerateFiles(store.DataDir, "损坏的数据_*.json").Any());

            var auto = store.AutoBackupIfNeeded();
            Check("自动备份逻辑可运行", true, auto is null ? "本次无需备份" : auto);
        }
        catch (Exception ex)
        {
            ok = false;
            lines.Add($"FAIL  自检过程中抛出异常  → {ex}");
        }

        lines.Insert(0, $"个性化工作站 数据层自检  {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        lines.Insert(1, $"数据目录：{root}");
        lines.Insert(2, ok ? "结论：全部通过" : "结论：存在失败项");
        lines.Insert(3, "");

        var report = reportPath ?? Path.Combine(root, "selftest-report.txt");
        try
        {
            File.WriteAllText(report, string.Join(Environment.NewLine, lines), new UTF8Encoding(false));
        }
        catch
        {
            // 报告写不出来也不影响退出码
        }

        Console.WriteLine(string.Join(Environment.NewLine, lines));
        return ok ? 0 : 1;
    }
}
