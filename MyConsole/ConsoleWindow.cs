using MyConsole.Properties;
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;
using System.Text;

namespace MyConsole
{
    public partial class ConsoleWindow : Form
    {
        // *** 新增緩衝區、緩衝旗標、鎖定物件 和 最大緩衝區大小 ***
        private List<string> _buffer = new List<string>();
        private bool _isBuffering = false;
        private object _bufferLock = new object(); // 用於多執行緒安全地存取緩衝區

        // 私有欄位，儲存最大緩衝區大小，默認值 1000
        private int _maxBufferSize = 1000;

        // 讓 AppConsole 可以存取
        internal Keys _shortcutKey = Keys.F12;


        public ConsoleWindow()
        {
            InitializeComponent();
            Icon = Resources.console_3350;
        }

        /// <summary>
        /// 設定控制台窗口顯示的最大緩衝區行數。
        /// </summary>
        /// <param name="maxSize">最大行數。設定為 0 或負數表示沒有大小限制。</param>
        public void SetMaxBufferSize(int maxSize)
        {
            _maxBufferSize = (maxSize >= 0) ? maxSize : 0;
            TrimBufferToSize();
        }

        /// <summary>
        /// 修剪緩衝區，使其不超過最大設定大小。
        /// </summary>
        private void TrimBufferToSize()
        {
            // 只在緩衝區有大小限制且當前大小超出限制時進行修剪
            if (_maxBufferSize > 0 && _buffer.Count > _maxBufferSize)
            {
                lock (_bufferLock) // 修剪緩衝區時也需要鎖定
                {
                    // 計算需要移除的最舊的行的數量
                    int itemsToRemove = _buffer.Count - _maxBufferSize;
                    // 從列表開頭移除指定數量的元素 (最舊的行)
                    _buffer.RemoveRange(0, itemsToRemove);
                }
            }
        }


        /// <summary>
        /// 設定切換控制台窗口顯示狀態的快捷鍵。
        /// </summary>
        /// <param name="key">要設定的快捷鍵。</param>
        public void SetShortcutKey(Keys key)
        {
            _shortcutKey = key;
        }

        /// <summary>
        /// 切換控制台窗口的顯示狀態 (顯示變隱藏，隱藏變顯示)，並控制緩衝。
        /// 這個方法由外部 (AppConsole) 或內部按鍵 (如 Escape) 呼叫。
        /// </summary>
        public void ToggleVisibilityAndBuffering()
        {
            // 確保操作在 UI 執行緒上
            if (this.InvokeRequired)
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    ToggleVisibilityAndBuffering(); // 再次呼叫自身，確保在 UI 執行緒上執行
                });
                return;
            }

            if (this.Visible) // 如果窗口當前是顯示的
            {
                this.Hide(); // 隱藏窗口
                this.TopMost = false; // 取消最上層顯示
                this.StartBuffering(); // 隱藏時開始緩衝
            }
            else // 如果窗口當前是隱藏的
            {
                // 在顯示窗口前，先檢查並顯示緩衝區中的內容
                // StopBufferingAndFlush() 會在排清後自動滾動到底部
                this.StopBufferingAndFlush();

                this.Show(); // 顯示窗口
                this.BringToFront(); // 帶到最前面
                this.TopMost = true; // 設為最上層顯示
            }
        }


        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // 如果按下設定的快捷鍵或 Escape 鍵
            if (keyData == _shortcutKey || keyData == Keys.Escape)
            {
                // 呼叫我們新加的切換顯示狀態方法來隱藏或顯示自己
                this.ToggleVisibilityAndBuffering();
                // 表示這個按鍵已經被我們處理了
                return true;
            }

            // 其他按鍵都交給基類處理
            // 全域快捷鍵由主程式的 ProcessCmdKey 截獲並通過 AppConsole 呼叫 HandleMainFormKeyPress
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                sfd.FileName = "ConsoleOutput_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        // 從 textBoxOutput 獲取文字
                        System.IO.File.WriteAllText(sfd.FileName, textBoxOutput.Text);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"保存檔案時發生錯誤: {ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Clear Console", "Question", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                lock (_bufferLock)
                {
                    _buffer.Clear(); // 清空緩衝區
                }
                textBoxOutput.Clear(); // 清空文本
            }
        }


        /// <summary>
        /// 公開方法，用於接收並安全地附加新的一行文字。在非緩衝時自動滾動到底部。
        /// </summary>
        public void AppendLine(object sender, string line)
        {
            // *** 首先檢查是否正在緩衝 ***
            if (_isBuffering)
            {
                // 如果正在緩衝，將文字加入緩衝區 (需要鎖定確保執行緒安全)
                lock (_bufferLock)
                {
                    _buffer.Add(line + Environment.NewLine); // 將行和換行符一起加入緩衝區

                    // 檢查緩衝區是否超出最大值，如果超出則丟棄最舊的行
                    if (_maxBufferSize > 0 && _buffer.Count > _maxBufferSize)
                    {
                        int itemsToRemove = _buffer.Count - _maxBufferSize;
                        _buffer.RemoveRange(0, itemsToRemove);
                    }
                }
            }
            else // 如果沒有在緩衝，照常處理 (使用 BeginInvoke 更新 UI)
            {
                // 檢查是否需要跨執行緒呼叫
                if (textBoxOutput.InvokeRequired)
                {
                    // BeginInvoke 實際的附加文字邏輯
                    textBoxOutput.BeginInvoke((MethodInvoker)delegate
                    {
                        // 在 UI 執行緒上附加文字
                        textBoxOutput.AppendText(line + Environment.NewLine);

                        // 【基本自動滾動】
                        // 在非緩衝時，總是自動滾動到底部
                        textBoxOutput.SelectionStart = textBoxOutput.TextLength;
                        textBoxOutput.ScrollToCaret();
                    });
                }
                else // 如果已經在 UI 執行緒上
                {
                    // 直接在 UI 執行緒上附加文字
                    textBoxOutput.AppendText(line + Environment.NewLine);

                    // 【基本自動滾動】
                    // 在非緩衝時，總是自動滾動到底部
                    textBoxOutput.SelectionStart = textBoxOutput.TextLength;
                    textBoxOutput.ScrollToCaret();
                }
            }
        }

        // *** 控制緩衝和排清的方法 (StartBuffering, StopBufferingAndFlush) ***

        /// <summary>
        /// 開始緩衝捕獲到的文字。
        /// </summary>
        public void StartBuffering()
        {
            _isBuffering = true;
        }

        /// <summary>
        /// 停止緩衝，並將所有緩衝區中的文字排清到 TextBox。
        /// </summary>
        public void StopBufferingAndFlush()
        {
            _isBuffering = false; // 停止緩衝

            // 確保排清操作在 UI 執行緒上執行
            if (textBoxOutput.InvokeRequired)
            {
                textBoxOutput.BeginInvoke((MethodInvoker)delegate
                {
                    // 在 UI 執行緒上執行這段程式碼
                    // *** 將緩衝區中的文字附加到 TextBox ***
                    lock (_bufferLock) // 鎖定以安全地訪問緩衝區
                    {
                        if (_buffer.Count > 0)
                        {
                            StringBuilder sb = new StringBuilder();
                            foreach (string line in _buffer)
                            {
                                sb.Append(line);
                            }
                            textBoxOutput.AppendText(sb.ToString());
                            _buffer.Clear(); // 排清後清空緩衝區
                        }
                    }

                    // 排清後總是滾動到底部
                    textBoxOutput.SelectionStart = textBoxOutput.TextLength;
                    textBoxOutput.ScrollToCaret();
                });
            }
            else // 如果已經在 UI 執行緒上
            {
                lock (_bufferLock)
                {
                    if (_buffer.Count > 0)
                    {
                        StringBuilder sb = new StringBuilder();
                        foreach (string line in _buffer)
                        {
                            sb.Append(line);
                        }
                        textBoxOutput.AppendText(sb.ToString());
                        _buffer.Clear();
                    }
                }

                // 排清後總是滾動到底部
                textBoxOutput.SelectionStart = textBoxOutput.TextLength;
                textBoxOutput.ScrollToCaret();
            }
        }

        // *** 處理視窗關閉事件 ***
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; // 取消關閉
                this.Hide();      // 改為隱藏

                StartBuffering(); // *** 在視窗隱藏時開始緩衝 ***
            }
            base.OnFormClosing(e);
        }
    }
}