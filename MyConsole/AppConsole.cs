using System;
using System.Windows.Forms; // 引入 Form 相關

namespace MyConsole // 你的類別庫命名空間
{
    // 這個靜態類別提供控制台模組的簡易 API
    public static class AppConsole
    {
        private static ConsoleOutputWriter _consoleOutputWriter;
        private static ConsoleWindow _debugConsoleWindow;

        // 【新增加】保存原始 Console.Out，以便在 Cleanup 時恢復 (可選)
        // private static TextWriter _originalConsoleOut;


        /// <summary>
        /// 初始化控制台重定向和顯示窗口。
        /// </summary>
        /// <param name="shortcutKey">用於切換控制台窗口顯示的快捷鍵 (默認 F12)。</param>
        /// <param name="maxBufferSize">控制台窗口的最大緩衝區行數 (默認 1000)。設定為 0 或負數表示沒有大小限制。</param> // 【新增加】最大緩衝區大小參數
        public static void Initialize(Keys shortcutKey = Keys.F12, int maxBufferSize = 1000) // <-- 【修改】增加 maxBufferSize 參數
        {
            // 避免重複初始化
            if (_consoleOutputWriter != null || _debugConsoleWindow != null)
            {
                // Console.WriteLine("ConsoleHelper 已經初始化過。"); // 可選提示
                return;
            }

            // *** 1. 設定 Console 重定向 ***
            // 【可選】保存原來的 Console.Out，以便在 Cleanup 時恢復
            // _originalConsoleOut = Console.Out;
            _consoleOutputWriter = new ConsoleOutputWriter();
            Console.SetOut(_consoleOutputWriter); // 將 Console.Out 重定向

            // *** 2. 設置 Console 窗口實例 ***
            _debugConsoleWindow = new ConsoleWindow(); // 創建窗口實例

            // 【新增加】設定 Console 窗口的最大緩衝區大小
            _debugConsoleWindow.SetMaxBufferSize(maxBufferSize);


            // *** 3. 訂閱事件 ***
            // ConsoleOutputWriter 捕獲到行後，通過事件通知 ConsoleWindow 來顯示或緩衝
            _consoleOutputWriter.LineReceived += _debugConsoleWindow.AppendLine;

            // *** 4. 啟動時隱藏並開始緩衝 ***
            // 默認行為是啟動時隱藏窗口並開始緩衝，節省性能
            _debugConsoleWindow.Hide();

            // *** 5. 立即開始緩衝，因為窗口是隱藏的 ***
            // 確保應用啟動時就處於緩衝狀態
            _debugConsoleWindow.StartBuffering();


            // *** 6. 將快捷鍵設定到 ConsoleWindow 內部 (需要 ConsoleWindow 中有 SetShortcutKey 方法) ***
            _debugConsoleWindow.SetShortcutKey(shortcutKey); // <--- 調用 ConsoleWindow 新加的方法

            // 可選：將 ConsoleWindow 設為 Owner
            // Initialize 方法可能需要接收主表單作為參數： Initialize(Form owner, Keys shortcutKey = Keys.F12, int maxBufferSize = 1000)
            // if (owner != null) _debugConsoleWindow.Owner = owner;
        }

        /// <summary>
        /// 處理可能的全域快捷鍵。應從主表單的 ProcessCmdKey 方法中呼叫。
        /// </summary>
        /// <param name="keyData">傳入的按鍵數據。</param>
        /// <returns>如果按鍵是設定的全域快捷鍵且已處理，返回 true；否則返回 false。</returns>
        public static bool HandleMainFormKeyPress(Keys keyData) // 保留：處理快捷鍵的方法
        {
            // 檢查 Console 窗口實例是否存在且未被處置
            if (_debugConsoleWindow != null && !_debugConsoleWindow.IsDisposed)
            {
                // 檢查傳入的按鍵是否是 ConsoleWindow 設定的全域快捷鍵
                // 因為 _shortcutKey 已經設為 internal，所以可以在同一個組件 (Class Library) 內存取
                if (keyData == _debugConsoleWindow._shortcutKey) // <-- 訪問 internal 的 _shortcutKey
                {
                    _debugConsoleWindow.ToggleVisibilityAndBuffering(); // 呼叫 ConsoleWindow 的切換方法
                    return true; // 表示全域快捷鍵被處理了
                }
            }

            // 如果不是設定的全域快捷鍵或 ConsoleWindow 不存在
            return false;
        }

        /// <summary>
        /// 清理控制台相關資源。應在應用程式關閉時呼叫。
        /// </summary>
        public static void Cleanup()
        {
            // 檢查 Console 窗口實例是否存在且未被處置
            if (_debugConsoleWindow != null && !_debugConsoleWindow.IsDisposed)
            {
                // 最重要的一步：取消訂閱事件！防止在窗口處置後，ConsoleOutputWriter 還嘗試呼叫其方法
                _consoleOutputWriter.LineReceived -= _debugConsoleWindow.AppendLine;

                // 明確地處置 Console 窗口，釋放其資源
                _debugConsoleWindow.Dispose();
                _debugConsoleWindow = null; // 將變數設為 null，釋放引用
            }

            // 處置 ConsoleOutputWriter 實例
            if (_consoleOutputWriter != null)
            {
                // Flush 任何剩餘的緩衝區內容 (雖然通常在 Cleanup 前會先關閉 Console 輸出，但確保清理)
                _consoleOutputWriter.Flush();
                _consoleOutputWriter.Dispose(); // 處置寫入器，釋放其資源
                _consoleOutputWriter = null; // 將變數設為 null，釋放引用
            }

            // 【可選】將 Console.Out 重置回原來的標準輸出，以便應用程式結束後 Console 輸出恢復正常
            // 如果應用程式完全結束，CLR 會自己處理，但顯式恢復是個好習慣。
            // if (_originalConsoleOut != null) Console.SetOut(_originalConsoleOut);
            // _originalConsoleOut = null; // 將變數設為 null
        }
        // AppConsole.cs 結束
    }
}