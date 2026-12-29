﻿// 首页只解释检查结果，所有检查都复用动作核心。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Open365
{
    public partial class ManagerForm
    {
        readonly string[] probes = { "security.check", "cleaner.scan", "startup.list", "network.diagnose" };
        readonly string[] destinations = { "security", "clean", "startup", "net" };
        readonly Label[] details = new Label[4];
        readonly int[] generation = new int[4];
        enum Health { Idle, Running, Ready, Attention, Unknown }
        readonly Health[] health = new Health[4];
        readonly ToolTip homeTips = new ToolTip();
        Panel pageHome;
        Label lblHomeVerdict, lblHomeSub, valSysSys, valSysCpu, valSysMem, valSysDisk, valSysUp;
        Button btnCheckup, sysRefresh;
        bool homeRan, sysLoaded;

        Label HomeText(string text, float size, bool strong)
        {
            return new Label { Text = text, AutoEllipsis = true, BackColor = Color.White, ForeColor = Theme.Text,
                Font = strong ? Theme.FB(size) : Theme.F(size), TextAlign = ContentAlignment.MiddleLeft };
        }

        void BuildHomePage()
        {
            pageHome = new Panel { Size = new Size(770, 470), Dock = DockStyle.Fill, AutoScroll = true, BackColor = PageBg };
            var stack = new Panel { Dock = DockStyle.Top, Height = 444, Width = 770 };
            pageHome.Controls.Add(stack);
            var banner = new Card { Width = stack.Width, Height = 104, Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right };
            stack.Controls.Add(banner);
            banner.Controls.Add(new PictureBox { Image = Program.MdlIcon(Glyph.Shield, Accent, 40),
                BackColor = Color.White, Bounds = new Rectangle(18, 20, 58, 64), SizeMode = PictureBoxSizeMode.CenterImage });
            lblHomeVerdict = HomeText("检查电脑状态", Theme.PtDisplay, true);
            lblHomeSub = HomeText("完整体检会联网检测网页访问。", Theme.PtBody, false);
            lblHomeSub.ForeColor = Theme.TextSub;
            lblHomeVerdict.SetBounds(88, 19, 500, 34);
            lblHomeSub.SetBounds(88, 54, 500, 30);
            lblHomeSub.Anchor = lblHomeVerdict.Anchor = banner.Anchor;
            banner.Controls.Add(lblHomeVerdict);
            banner.Controls.Add(lblHomeSub);
            btnCheckup = MakeBtn("开始体检", 136, 42, true);
            btnCheckup.Name = btnCheckup.AccessibleName = "Open365.Gui.Checkup";
            btnCheckup.Location = new Point(612, 31);
            btnCheckup.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCheckup.Click += delegate { RunCheckup(true); };
            banner.Controls.Add(btnCheckup);

            var titlesByRow = new Label[4];
            var tasks = new Card { Bounds = new Rectangle(0, 116, stack.Width, 248), Anchor = banner.Anchor };
            stack.Controls.Add(tasks);
            string[] titles = { "安全防护", "磁盘清理", "开机启动", "网络诊断" };
            string[] actions = { "查看防护", "选择文件", "管理启动项", "检查网络" };
            string[] icons = { Glyph.Shield, Glyph.Broom, Glyph.Power, Glyph.Wifi };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                int y = 62 * i;
                if (i > 0) tasks.Controls.Add(new Panel { Bounds = new Rectangle(20, y, 730, 1),
                    BackColor = Theme.Divider, Anchor = banner.Anchor });
                tasks.Controls.Add(new PictureBox { Bounds = new Rectangle(20, y+13, 34, 36),
                    BackColor = Color.White, Image = Program.MdlIcon(icons[i], Accent, 21), SizeMode = PictureBoxSizeMode.CenterImage });
                Label title = HomeText(titles[i], Theme.PtStrong, true);
                titlesByRow[i] = title;
                title.SetBounds(66, y+12, 94, 38);
                tasks.Controls.Add(title);
                details[i] = HomeText("", Theme.PtBody, false);
                details[i].SetBounds(168, y+10, 438, 42);
                details[i].Anchor = banner.Anchor;
                details[i].Name = "Open365.Result." + probes[i];
                tasks.Controls.Add(details[i]);
                var go = MakeBtn(actions[i], 118, 32, false);
                go.Location = new Point(630, y+15);
                go.Anchor = btnCheckup.Anchor;
                go.Name = go.AccessibleName = "Open365.Home." + destinations[i];
                go.Click += delegate { ShowPage(destinations[index]); };
                tasks.Controls.Add(go);
                InvalidateCheck(i);
            }
            var sys = new TableLayoutPanel { Bounds = new Rectangle(0, 376, 770, 68), Anchor = banner.Anchor,
                ColumnCount = 6, RowCount = 1, BackColor = PageBg, Padding = new Padding(6, 0, 0, 0) };
            stack.Controls.Add(sys);
            var names = new[] { "系统", "处理器", "内存用量", "C 盘", "已开机" };
            var values = new Label[5];
            for (int i = 0; i < names.Length; i++)
            {
                sys.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
                var cell = new Panel { Dock = DockStyle.Fill };
                var caption = HomeText(names[i], Theme.PtCaption, false);
                caption.BackColor = PageBg; caption.ForeColor = Theme.TextSub;
                caption.Dock = DockStyle.Top; caption.Height = 24;
                var value = HomeText("—", Theme.PtCaption, true);
                value.BackColor = PageBg; value.Dock = DockStyle.Top; value.Height = 26;
                values[i] = value;
                cell.Controls.Add(value); cell.Controls.Add(caption);
                sys.Controls.Add(cell, i, 0);
            }
            valSysSys = values[0]; valSysCpu = values[1]; valSysMem = values[2]; valSysDisk = values[3]; valSysUp = values[4];
            sys.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
            sysRefresh = MakeBtn("刷新", 60, 28, false);
            sysRefresh.Name = sysRefresh.AccessibleName = "Open365.Gui.SysInfo";
            sysRefresh.Anchor = AnchorStyles.Right;
            sysRefresh.Click += delegate { sysLoaded = false; LoadSysInfo(); };
            sys.Controls.Add(sysRefresh, 5, 0);
            // 缩放后按实际宽度排版，窄屏把结果放到标题下，不挤压右侧操作。
            Action fit = delegate {
                if (!stack.IsHandleCreated) return;
                int width = tasks.ClientSize.Width;
                bool compact = width < Dpi.Px(600);
                for (int i = 0; i < details.Length; i++)
                {
                    titlesByRow[i].SetBounds(Dpi.Px(66), Dpi.Px(62*i + (compact ? 5 : 12)),
                        Dpi.Px(94), Dpi.Px(compact ? 24 : 38));
                    int x = Dpi.Px(compact ? 66 : 168);
                    details[i].SetBounds(x, Dpi.Px(62*i + (compact ? 28 : 10)),
                        Math.Max(1, width - x - Dpi.Px(150)), Dpi.Px(compact ? 29 : 42));
                }
                lblHomeSub.Height = Dpi.Px(compact ? 44 : 30);
                lblHomeSub.Top = Dpi.Px(compact ? 46 : 54);
                lblHomeVerdict.Top = Dpi.Px(compact ? 11 : 19);
            };
            tasks.Resize += delegate { fit(); };
            tasks.HandleCreated += delegate { fit(); };
            Disposed += delegate { homeTips.Dispose(); };
        }

        void LoadSysInfo()
        {
            if (sysLoaded) return;
            sysLoaded = true; sysRefresh.Enabled = false;
            Act("sysinfo.check", null, delegate(string json) {
                sysRefresh.Enabled = true;
                foreach (var l in new[] { valSysSys, valSysCpu, valSysMem, valSysDisk, valSysUp }) {
                    l.Text = "—"; homeTips.SetToolTip(l, null);
                }
                PopulateSysInfo(json);
            });
        }

        void InvalidateCheck(int i)
        {
            generation[i]++;
            health[i] = Health.Idle;
            homeTips.SetToolTip(details[i], null);
            details[i].ForeColor = Theme.TextSub;
            details[i].Text = new[] { "检查 Defender、防火墙和系统更新", "查看临时文件和缓存，确认后才会清理",
                "查看哪些应用会在登录时自动运行", "联网检查网页、DNS 和代理设置" }[i];
            UpdateCheckSummary();
        }

        void RunCheckup(bool full)
        {
            homeRan = true;
            for (int i = 0; i < (full ? 4 : 1); i++)
            {
                if (health[i] == Health.Running) continue;
                int index = i;
                int ticket = ++generation[i];
                health[i] = Health.Running;
                details[i].Text = "正在检查…";
                details[i].ForeColor = Theme.TextSub;
                Act(probes[i], null, delegate(string json) {
                    if (ticket == generation[index]) ShowCheck(index, Program.ParseJson(json));
                });
            }
            UpdateCheckSummary();
        }

        void ShowCheck(int i, Dictionary<string, object> d)
        {
            // 功能页复查比尚未结束的首页扫描新。晚到的旧结果不覆盖新状态。
            generation[i]++;
            Health state = Health.Unknown;
            string text = "未取得结果，请打开此项重试";
            var items = Program.Arr(d, "items");
            if (i == 0 && Program.Arr(d, "problems") != null)
            {
                var def = Program.Obj(d, "defender");
                var fw = Program.Obj(d, "firewall");
                var up = Program.Obj(d, "update");
                if (!Program.Bool(def,"available") || !Program.Bool(fw,"available") ||
                    !Program.Bool(up,"available") || Program.Str(up,"start_mode") == "")
                    text = "有防护状态未能确认，请查看详情";
                else if (Program.Arr(d, "problems").Length > 0)
                {
                    state = Health.Attention;
                    text = Convert.ToString(Program.Arr(d, "problems")[0]);
                }
                else if (Program.Bool(def,"realtime_enabled") && Program.Bool(def,"antivirus_enabled") &&
                         Program.Bool(fw,"all_on") && Program.Str(up,"start_mode") != "Disabled")
                {
                    state = Health.Ready; text = "防护已开启，更新服务可用";
                }
            }
            else if (i == 1 && items != null && d.ContainsKey("total_bytes"))
            {
                state = Health.Ready;
                long bytes = Program.Long(d,"total_bytes");
                text = bytes > 0 ? "扫描到 " + HumanSize(bytes) + "，可按需选择清理" : "未发现可清理的文件";
            }
            else if (i == 2 && items != null)
            {
                int enabled = 0, optional = 0;
                foreach (var item in items)
                {
                    var entry = item as Dictionary<string, object>;
                    if (Program.Str(entry, "state") != "enabled") continue;
                    enabled++;
                    if (Program.Str(entry,"advice") == "optional") optional++;
                }
                state = Health.Ready;
                text = enabled + " 项随登录启动" + (optional > 0 ? "，其中 " + optional + " 项可按需关闭" : "");
            }
            else if (i == 3 && Program.Obj(d, "tests") != null && Program.Obj(d, "tests").ContainsKey("web_works"))
            {
                bool ok = Program.Bool(Program.Obj(d,"tests"),"web_works");
                state = ok ? Health.Ready : Health.Attention;
                text = ok ? "测试网页可以访问" : "测试网页未连通，请检查网络设置";
            }
            health[i] = state;
            details[i].Text = text;
            details[i].ForeColor = state == Health.Ready ? Theme.Text : Theme.WarnInk;
            homeTips.SetToolTip(details[i], text);
            UpdateCheckSummary();
        }

        void UpdateCheckSummary()
        {
            int pending = Array.IndexOf(health, Health.Attention);
            int running = Array.FindAll(health, v => v == Health.Running).Length;
            int idle = Array.FindAll(health, v => v == Health.Idle).Length;
            int unknown = Array.FindAll(health, v => v == Health.Unknown).Length;
            btnCheckup.Enabled = running == 0 || (idle > 0 && idle + running == 4);
            btnCheckup.Text = idle > 0 ? "完整体检" : running > 0 ? "体检中…" : "重新体检";
            lblHomeVerdict.Text = pending == 0 ? "请检查安全防护" : pending == 3 ? "请检查网络连接" :
                unknown > 0 ? "部分状态未确认" : running > 0 ? "正在检查电脑" :
                idle > 0 ? (health[0] == Health.Ready ? "系统防护已开启" : "选择要检查的项目") : "已检查，未发现异常";
            lblHomeVerdict.ForeColor = pending >= 0 || unknown > 0 ? Theme.WarnInk : Theme.Text;
            lblHomeSub.Text = idle > 0 ? "完整体检会联网测试网页。可直接打开下方工具。" :
                running > 0 ? "已返回 " + (4-running) + " / 4 项结果，可先处理已完成项" :
                "最近检查 " + DateTime.Now.ToString("HH:mm") + (unknown > 0 ? " · " + unknown + " 项未确认" : " · 不会自动更改设置");
        }
    }
}
