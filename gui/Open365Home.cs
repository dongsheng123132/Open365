// 首页只解释检查结果，所有检查都复用动作核心。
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
        Button btnCheckup, btnAdvice, sysRefresh;
        Label lblHomeStatus, signal;
        int adviceIndex = -1;
        long signatureAge;
        bool homeRan, sysLoaded;

        Label HomeText(string text, float size, bool strong)
        {
            return new Label { Text = text, AutoEllipsis = true, BackColor = Color.White, ForeColor = Theme.Text,
                Font = strong ? Theme.FB(size) : Theme.F(size), TextAlign = ContentAlignment.MiddleLeft };
        }

        void BuildHomePage()
        {
            pageHome = new Panel { Size = new Size(770, 470), Dock = DockStyle.Fill, AutoScroll = true, BackColor = PageBg };
            var stack = new Panel { Dock = DockStyle.Top, Height = 522, Width = 770 };
            pageHome.Controls.Add(stack);
            var banner = new Coast { Width = stack.Width, Height = 212,
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right };
            stack.Controls.Add(banner);
            signal = HomeText("●", 12, false);
            signal.SetBounds(6, 20, 22, 24);
            lblHomeStatus = HomeText("", Theme.PtCaption, false);
            lblHomeStatus.SetBounds(30, 20, 310, 24);
            lblHomeVerdict = HomeText("", 22, true);
            lblHomeVerdict.SetBounds(4, 48, 412, 48);
            lblHomeSub = HomeText("", Theme.PtBody, false);
            lblHomeSub.SetBounds(7, 96, 415, 42);
            lblHomeStatus.ForeColor = lblHomeSub.ForeColor = Theme.TextSub;
            foreach (Label l in new[] { signal, lblHomeStatus, lblHomeVerdict, lblHomeSub })
            {
                l.BackColor = Color.Transparent;
                banner.Controls.Add(l);
            }
            btnAdvice = MakeBtn("", 144, 40, true);
            btnAdvice.Name = "Open365.Gui.Advice";
            btnAdvice.Location = new Point(10, 150);
            btnAdvice.Click += delegate { if (adviceIndex >= 0) ShowPage(destinations[adviceIndex]); };
            banner.Controls.Add(btnAdvice);
            btnCheckup = MakeBtn("完整体检", 124, 40, true);
            btnCheckup.Name = btnCheckup.AccessibleName = "Open365.Gui.Checkup";
            btnCheckup.Click += delegate { RunCheckup(true); };
            homeTips.SetToolTip(btnCheckup, "只读检查四项，网络诊断会访问测试网站");
            banner.Controls.Add(btnCheckup);

            var tasks = new Card { Bounds = new Rectangle(0, 212, stack.Width, 248), Anchor = banner.Anchor };
            stack.Controls.Add(tasks);
            string[] titles = { "安全防护", "磁盘清理", "开机启动", "网络诊断" };
            string[] icons = { Glyph.Shield, Glyph.Broom, Glyph.Power, Glyph.Wifi };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                int y = 62 * i;
                if (i > 0) tasks.Controls.Add(new Panel { Bounds = new Rectangle(20, y, 730, 1),
                    BackColor = Theme.Divider, Anchor = banner.Anchor });
                var go = new Button { Bounds = new Rectangle(12, y+3, 746, 56), Anchor = banner.Anchor,
                    Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat, BackColor = Theme.Surface,
                    ForeColor = Theme.NavBg, Font = Theme.FB(Theme.PtStrong), Text = "  " + titles[i],
                    TextImageRelation = TextImageRelation.ImageBeforeText, ImageAlign = ContentAlignment.MiddleLeft,
                    TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8,0,0,0),
                    Image = Program.MdlIcon(icons[i], Theme.TextSub, 20) };
                go.FlatAppearance.BorderSize = 0;
                go.FlatAppearance.MouseOverBackColor = Theme.BrandSoft;
                go.Name = go.AccessibleName = "Open365.Home." + destinations[i];
                go.Click += delegate { ShowPage(destinations[index]); };
                tasks.Controls.Add(go);
                details[i] = HomeText("", Theme.PtBody, false);
                details[i].SetBounds(128, 6, 580, 44);
                details[i].TextAlign = ContentAlignment.MiddleRight;
                details[i].Anchor = banner.Anchor;
                details[i].Name = "Open365.Result." + probes[i];
                var arrow = HomeText("›", 16, false);
                arrow.ForeColor = Theme.TextSub;
                arrow.SetBounds(716, 6, 26, 44);
                arrow.Anchor = AnchorStyles.Right | AnchorStyles.Top;
                foreach (var label in new[] { details[i], arrow })
                {
                    label.BackColor = Color.Transparent;
                    label.Click += delegate { go.PerformClick(); };
                    go.Controls.Add(label);
                }
                EventHandler highlight = delegate {
                    bool hot = go.ClientRectangle.Contains(go.PointToClient(Cursor.Position));
                    go.BackColor = hot ? Theme.BrandSoft : Theme.Surface;
                    details[index].BackColor = arrow.BackColor = go.BackColor;
                };
                foreach (Control part in new Control[] { go, details[i], arrow })
                {
                    part.MouseEnter += highlight;
                    part.MouseLeave += highlight;
                }
                InvalidateCheck(i);
            }
            var sys = new TableLayoutPanel { Bounds = new Rectangle(0, 466, 770, 56), Anchor = banner.Anchor,
                ColumnCount = 6, RowCount = 1, BackColor = PageBg, Padding = new Padding(6, 0, 0, 0) };
            sys.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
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
            sysRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sysRefresh.Margin = new Padding(0, 12, 2, 0);
            sysRefresh.Click += delegate { sysLoaded = false; LoadSysInfo(); };
            sys.Controls.Add(sysRefresh, 5, 0);
            Action fit = delegate {
                if (!banner.IsHandleCreated) return;
                int width = Math.Max(1, Math.Min(Dpi.Px(415), banner.Width - Dpi.Px(16)));
                lblHomeVerdict.Width = lblHomeSub.Width = width;
                lblHomeStatus.Width = Math.Max(1,width - Dpi.Px(36));
                UpdateButtons();
            };
            banner.Resize += delegate { fit(); };
            banner.HandleCreated += delegate { fit(); };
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
            if (i == 0) signatureAge = 0;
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
                    if (!Program.Bool(fw,"all_on")) text = "部分防火墙配置未开启，请核对防护设置。";
                    else if (!Program.Bool(def,"realtime_enabled") || !Program.Bool(def,"antivirus_enabled"))
                        text = "Defender 防护未完全开启，请核对当前杀毒软件。";
                    else if (Program.Str(up,"start_mode") == "Disabled") text = "Windows 更新服务已禁用。";
                    else if (Program.Arr(d,"problems").Length == 1 && Program.Long(def,"signature_age_days") > 7)
                        signatureAge = Program.Long(def,"signature_age_days");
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
            int issues = Array.FindAll(health, v => v == Health.Attention).Length;
            adviceIndex = pending >= 0 ? pending : Array.IndexOf(health, Health.Unknown);
            bool stale = pending == 0 && signatureAge > 7;
            signal.ForeColor = issues > 0 ? Theme.Signal : unknown > 0 ? Theme.Warn :
                running > 0 || idle == 4 ? Theme.Brand : Theme.Ok;
            string status = running > 0 ? "正在体检" : idle == 4 ? "电脑体检" :
                idle > 0 ? "已检查 " + (4-idle) + " 项" : "体检完成";
            lblHomeStatus.Text = status + (issues > 0 ? "  ·  " + issues + " 项需处理" : "") +
                (unknown > 0 ? "  ·  " + unknown + " 项未确认" : "");
            lblHomeVerdict.Text = stale ? "病毒库需要更新" : pending == 0 ? "请检查安全防护" :
                pending == 3 ? "请检查网络连接" : unknown > 0 ? "部分状态未确认" :
                running > 0 ? "正在检查电脑" : idle > 0 ? (health[0] == Health.Ready ?
                "系统防护已开启" : "选择要检查的项目") : "未发现异常";
            lblHomeSub.Text = stale ? "距上次更新已有 " + signatureAge + " 天，实时防护已开启。" :
                adviceIndex >= 0 ? details[adviceIndex].Text :
                idle > 0 ? "完整体检会联网测试网页，不会更改设置。" :
                running > 0 ? "已返回 " + (4-running) + " / 4 项结果，可先查看已完成项。" :
                "最近检查 " + DateTime.Now.ToString("HH:mm") + "  ·  未更改任何设置";
            btnAdvice.Text = btnAdvice.AccessibleName = stale ? "查看更新建议" :
                pending == 0 ? "查看防护" : pending == 3 ? "查看网络诊断" : "查看未确认项";
            UpdateButtons();
        }

        void UpdateButtons()
        {
            bool show = adviceIndex >= 0;
            btnAdvice.Visible = show;
            if (show) homeTips.SetToolTip(btnAdvice, "打开对应页面查看详情，不会自动修改设置");
            ((RoundBtn)btnCheckup).Solid = !show;
            int gap = btnCheckup.Parent.IsHandleCreated ? Dpi.Px(12) : 12;
            btnCheckup.Location = new Point(show ? btnAdvice.Right + gap : btnAdvice.Left, btnAdvice.Top);
            btnCheckup.Invalidate();
        }
    }
}
