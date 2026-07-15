using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DesktopNote
{
    public partial class Form1 : Form
    {
        //========Win32 API 声明（类内部，方法外部）=======

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
  
        //======常量======
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WS_EX_TOOLWINDOW = 0x80;//工具窗口，无任务栏
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const int WM_QUERYENDSESSION = 0x0011;
        private const int WM_SYSCOMMAND = 0X0112;
        private const int SC_MINIMIZE = 0xF020;
        private const int SC_MINIMIZE_ALL = 0xF032;
        private const int WM_SHOWWINDOW = 0x0018;
        private const int WM_ACTIVATEAPP = 0x001C;
        private bool isDesktopMode=false;

        //=========构造函数========

        public Form1()
        {
            InitializeComponent();

            //开启双缓冲，缓解渲染黑块
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();

            //设置无边框
            this.FormBorderStyle = FormBorderStyle.None;

            //设置置顶
            this.TopMost = true;

            //关键：设置工具窗口，彻底隐藏任务栏按钮
            int exStyle = GetWindowLong(this.Handle, GWL_EXSTYLE);
            exStyle |= WS_EX_TOOLWINDOW;
            //exStyle |= WS_EX_NOACTIVATE;
            SetWindowLong(this.Handle, GWL_EXSTYLE, exStyle);
            this.ShowInTaskbar = false;

            //启动自动贴右上角
            MoveToTopRight();

            //开启定时器
            timer1.Start();

        }

        //=======方法======

        #region 窗口固定右上角
        private void MoveToTopRight()
        {
            Screen screen = Screen.PrimaryScreen;
            Rectangle workArea = screen.WorkingArea;
            //窗口贴右上角，留10像素边距
            int x = workArea.Right - this.Width - 50;
            int y = workArea.Top + 50;
            this.Location = new Point(x, y);

        }
        #endregion

        #region 模拟桌面（无黑屏，兼容全系统）
        private void PinToDesktop()
        {
            //取消置顶，窗口停留在普通窗口底层，桌面图标上层
            this.TopMost = false;

            MoveToTopRight();
            MessageBox.Show("已固定桌面右上角，不占用任务栏");
        }
        #endregion

        #region 托盘相关逻辑
        ////窗体关闭事件：点x最小化到托盘，不退出
        //private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        //{
        //    //区分是点击托盘退出还是窗口关闭
        //    if (e.CloseReason == CloseReason.UserClosing)
        //    {
        //        e.Cancel = true;
        //        this.Hide();
        //        notifyIcon1.ShowBalloonTip(1000, "桌面便笺", "已最小化至托盘", ToolTipIcon.Info);
        //    }
        //}

        //双击托盘图标显示窗口
        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            this.Show();
            this.TopMost |= true;
            this.WindowState = FormWindowState.Normal;
            MoveToTopRight();
        }

        //托盘菜单，显示
        private void tsmiShow_Click(object sender, EventArgs e)
        {
            this.Show();
            this.TopMost= true;
            MoveToTopRight();
        }

        //托盘菜单，隐藏
        private void tsmiHide_Click(object sender, EventArgs e)
        {
            AutoSaveTodo();
            this.TopMost=false;
            this.Hide();
        }

        //托盘菜单，退出程序
        private void tsmiExit_Click(object sender, EventArgs e)
        {
            AutoSaveTodo();
            notifyIcon1.Visible = false;
            Application.Exit();
        }
        #endregion

        #region 自动保存
        private void AutoSaveTodo()
        {
            try
            {
                string path = Path.Combine(Application.StartupPath, "todo.txt");
                File.WriteAllText(path, richTextBox1.Text, Encoding.UTF8);
            }
            catch
            {
                //读写异常静默忽略，不弹窗干扰使用
            }
        }
        #endregion

        #region 启动读取文件
        private void Form1_Load(object sender, EventArgs e)
        {
            string path = Path.Combine(Application.StartupPath, "todo.txt");
            //下一句读取文件存储目录，以后用到再取消注释
            //MessageBox.Show("当前文件存储目录：\n" + Path.GetDirectoryName(path));
            if (File.Exists(path))
            {
                try
                {
                    richTextBox1.Text = File.ReadAllText(path, Encoding.UTF8);
                }
                catch { }
            }
        }
        #endregion

        #region 系统级操作处理     
        protected override void WndProc(ref Message m)
        {
            // 调试：只打印关键消息
            if (m.Msg == 0x0112 || m.Msg == 0x0018 || m.Msg == 0x0046 || m.Msg == 0x0047 || m.Msg == 0x0005 || m.Msg == 0x0003 || m.Msg == 0x001C || m.Msg == 0x0086)
            {
                Debug.WriteLine($"[WndProc] Msg=0x{m.Msg:X4}, WParam=0x{m.WParam.ToInt64():X}, LParam=0x{m.LParam.ToInt64():X}, Visible={this.Visible}, State={this.WindowState}, Location={this.Location}");
            }

            //判断系统关机/注销并自动保存
            if (m.Msg == WM_QUERYENDSESSION)
            {
                AutoSaveTodo();
            }
            else
            {
                base.WndProc(ref m);
            }
        }
        #endregion

        #region 手动保存txt
        private void savebtn_Click(object sender, EventArgs e)
        {
            AutoSaveTodo();
            MessageBox.Show("已保存");
        }
        #endregion

        #region 手动读取txt
        private void readbtn_Click(object sender, EventArgs e)
        {
            string path = Path.Combine(Application.StartupPath, "todo.txt");
            if (File.Exists(path))
            {
                try
                {
                    richTextBox1.Text = File.ReadAllText(path, Encoding.UTF8);
                    MessageBox.Show("读取成功");
                }
                catch
                {
                    MessageBox.Show("读取失败");
                }
            }
            else
            {
                MessageBox.Show("暂无保存记录");
            }
        }
        #endregion

        #region 定时器：显示日期与时间
        private void timer1_Tick(object sender, EventArgs e)
        {
            lblDateTime.Text = DateTime.Now.ToString("yyyy年MM月dd日hh:mm:ss dddd");
        }
        
        private void Form1_Activated(object sender, EventArgs e)
        {
            this.Opacity = 1.0;
            //this.Size = new Size(316, 414);
            //this.richTextBox1.Size = new Size(310, 335);
        }

        private void Form1_Deactivate(object sender, EventArgs e)
        {
            //异步延迟赋值，避开窗口失焦渲染冲突，杜绝参数错误异常
            this.BeginInvoke(new Action(() =>
            {
                this.Opacity = 0.4;
                //this.Size = new Size(316, 70);
            }));
        }
        #endregion
    }
}
