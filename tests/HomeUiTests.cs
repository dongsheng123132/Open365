// 真实窗体 + 隔离输入。-Live 只跑只读体检，网络探测显式开启。
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
using System.Threading;

namespace Open365
{
    public partial class ManagerForm
    {
        static void Expect(bool ok, string name)
        {
            if (!ok) { Console.WriteLine("[FAIL] " + name); Environment.Exit(1); }
            Console.WriteLine("[PASS] " + name);
        }

        static void WaitUntil(Func<bool> ready)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (!ready())
            {
                Application.DoEvents();
                if (watch.Elapsed.TotalSeconds > 135) throw new Exception("timeout");
                Thread.Sleep(30);
            }
        }

        void Snapshot(string file)
        {
            Application.DoEvents();
            using (var b = new Bitmap(Width, Height))
            {
                DrawToBitmap(b, new Rectangle(0,0,Width,Height));
                b.Save(file, ImageFormat.Jpeg);
            }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Dpi.Init();
            Program.EngineDir = Path.Combine(Program.AppDir, "engine");
            using (var f = new ManagerForm())
            {
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-12000,-12000);
                f.ShowInTaskbar = false;
                f.Show();
                if (args.Length > 1)
                {
                    f.ShowPage("home");
                    WaitUntil(() => f.health[0] != Health.Running);
                    Expect(f.health[3] == Health.Idle, "no network probe on launch");
                    f.btnCheckup.PerformClick();
                    WaitUntil(() => Array.IndexOf(f.health, Health.Running) == -1 && f.sysRefresh.Enabled);
                    for (int i=0;i<4;i++) Console.WriteLine(f.probes[i]+" "+f.health[i]+" "+f.details[i].Text);
                    f.Snapshot(args[0]+"-live.jpg");
                    Expect(Array.IndexOf(f.health, Health.Idle) == -1, "all probes returned");
                    foreach (var page in f.destinations)
                    {
                        ((Button)f.Controls.Find("Open365.Home."+page, true)[0]).PerformClick();
                        Expect(f.current == page, "shortcut "+page);
                        WaitUntil(() => !(f.netBusy || f.cleanBusy || f.secBusy || f.startupBusy));
                        if (page == "clean")
                        {
                            Expect(f.lblCleanInfo.Width >= Dpi.Px(280) && f.lblCleanInfo.Left >= f.btnCleanRun.Parent.Width &&
                                   f.lblCleanInfo.Text.Length > 0, "cleanup summary visible");
                            Expect(f.gridClean.Columns["human"].Width >= Dpi.Px(98), "cleanup amount fits");
                        }
                        f.Snapshot(args[0]+"-"+page+".jpg");
                        f.ShowPage("home");
                    }
                }
                else
                {
                    f.homeRan = f.sysLoaded = true;
                    f.ShowPage("home");
                    f.ShowCheck(0,null);
                    f.ShowCheck(1,Program.ParseJson("{\"total_bytes\":1073741824,\"items\":[]}"));
                    f.ShowCheck(2,Program.ParseJson("{\"items\":[{\"state\":\"enabled\",\"advice\":\"optional\"}]}"));
                    f.ShowCheck(3,Program.ParseJson("{\"tests\":{\"web_works\":true}}"));
                    Expect(f.details[1].Text.Contains("GB") && f.details[2].Text.Contains("1 项"), "incremental results");
                    Expect(f.lblHomeVerdict.Text.Contains("未确认"),"missing security result is not healthy");
                    f.ShowCheck(0,Program.ParseJson("{\"defender\":{\"available\":false},\"problems\":[]}"));
                    Expect(f.health[0] == Health.Unknown, "unavailable provider");
                    f.ShowCheck(0,Program.ParseJson("{\"defender\":{\"available\":true,\"realtime_enabled\":true,\"antivirus_enabled\":true},\"update\":{\"available\":true,\"start_mode\":\"Manual\"},\"firewall\":{\"available\":true,\"all_on\":true},\"problems\":[]}"));
                    Expect(f.lblHomeVerdict.Text.Contains("未发现异常"),"healthy, optional cleanup");
                    f.ShowCheck(3,Program.ParseJson("{\"tests\":{\"web_works\":false}}"));
                    Expect(f.lblHomeVerdict.Text.Contains("网络"),"network failure");
                    for (int i=1;i<4;i++) { f.ShowCheck(i,null); Expect(f.health[i]==Health.Unknown, "failed probe "+i); }
                    Expect(!f.navButtons["process"].Visible && f.more.Visible, "compact menu");
                    f.more.PerformClick();
                    Application.DoEvents();
                    Console.WriteLine("expanded nav " + f.navFlow.ClientSize + " last " + f.navButtons["focus"].Bounds);
                    f.Snapshot(args[0]+"-tools.jpg");
                    Expect(!f.navFlow.HorizontalScroll.Visible && f.navButtons["focus"].Bottom <= f.navFlow.ClientSize.Height, "expanded tools fit");
                    foreach (var key in f.extraPages) Expect(f.navButtons[key].Visible, "reachable " + key);
                    f.more.PerformClick();
                    f.ShowCheck(0,Program.ParseJson("{\"defender\":{\"available\":true,\"realtime_enabled\":true,\"antivirus_enabled\":true,\"signature_age_days\":18},\"update\":{\"available\":true,\"start_mode\":\"Manual\"},\"firewall\":{\"available\":true,\"all_on\":false},\"problems\":[\"病毒库已 18 天没更新\",\"防火墙未开启\"]}"));
                    Expect(f.lblHomeSub.Text.Contains("防火墙") && !f.lblHomeVerdict.Text.Contains("病毒库"), "firewall takes priority");
                    Expect(CleanHistoryText("{\"receipts\":[{\"status\":\"partial\",\"total_freed_bytes\":1073741824}],\"orphans\":[{}]}").Contains("部分完成"), "clean history");
                    Expect(CleanHistoryText(null).Contains("未能读取"), "missing history");
                    f.ShowCheck(0,Program.ParseJson("{\"defender\":{\"available\":true,\"realtime_enabled\":true,\"antivirus_enabled\":true,\"signature_age_days\":18},\"update\":{\"available\":true,\"start_mode\":\"Manual\"},\"firewall\":{\"available\":true,\"all_on\":true},\"problems\":[\"病毒库已 18 天没更新\"]}"));
                    f.ShowCheck(1,Program.ParseJson("{\"total_bytes\":1073741824,\"items\":[]}"));
                    f.ShowCheck(2,Program.ParseJson("{\"items\":[{\"state\":\"enabled\"}]}"));
                    f.ShowCheck(3,Program.ParseJson("{\"tests\":{\"web_works\":true}}"));
                    Expect(f.lblHomeVerdict.Text.Contains("病毒库") && f.lblHomeSub.Text.Contains("18 天") &&
                        f.btnAdvice.Visible && f.adviceIndex == 0, "signature advice");
                    f.valSysSys.Text = "Windows 11";
                    f.valSysCpu.Text = "Intel Core i5";
                    f.valSysMem.Text = "6.2 / 16 GB";
                    f.valSysDisk.Text = "可用 132 GB";
                    f.valSysUp.Text = "3 小时";
                    foreach (int w in new[]{1000,880})
                    {
                        f.ClientSize = Dpi.Px(new Size(w, w==880?540:640));
                        Application.DoEvents();
                        Console.WriteLine("layout " + f.details[0].Bounds + " parent " + f.details[0].Parent.Bounds + " check " + f.btnCheckup.Bounds);
                        foreach (var label in f.details)
                            Expect(label.Width >= Dpi.Px(220) && label.Right < label.Parent.Width-Dpi.Px(30),"result width "+w);
                        Expect(f.btnCheckup.Right <= f.btnCheckup.Parent.Width && f.btnCheckup.Top >= f.lblHomeSub.Bottom && f.btnCheckup.Left > f.btnAdvice.Right, "CTA bounds");
                        Expect(f.sysRefresh.Parent.ClientRectangle.Contains(f.sysRefresh.Bounds), "refresh fits table");
                        f.Snapshot(args[0]+"-"+w+".jpg");
                    }
                    f.secBusy = true; // 切换页面时不向测试机发起真实检查
                    f.btnAdvice.PerformClick();
                    Expect(f.current == "security" && f.header.Visible && f.btnSecSig.Visible, "advice opens security");
                    f.ShowPage("home");
                    f.InvalidateCheck(0);
                    Expect(!f.btnAdvice.Visible && !f.lblHomeSub.Text.Contains("18 天"), "stale advice removed");
                }
            }
            return 0;
        }
    }
}
