using System;
using System.IO;
using System.Text;
using System.Threading; // 如果需要使用 Interlocked

// 這個類別用於捕獲 Console.WriteLine 的輸出
public class ConsoleOutputWriter : TextWriter
{
    // 當接收到一行文字時觸發的事件
    // EventHandler<string> 表示事件處理器接收一個 string 參數 (這裡就是捕獲到的那一行文字)
    public event EventHandler<string> LineReceived;

    // 為了處理不同執行緒的 Write/WriteLine 呼叫，我們可能需要一個緩衝區和鎖
    private StringBuilder _buffer = new StringBuilder();
    private object _lock = new object(); // 用於同步緩衝區的存取

    // 必須覆寫 Encoding 屬性
    public override Encoding Encoding
    {
        get { return Encoding.UTF8; } // 或其他你需要的編碼
    }

    // 覆寫 Write 方法 (接收單個字元)
    public override void Write(char value)
    {
        lock (_lock) // 在操作緩衝區時加鎖，保證執行緒安全
        {
            _buffer.Append(value);
            // 如果是換行符，表示一行結束了，處理整行
            if (value == '\n')
            {
                ProcessLine(_buffer.ToString());
                _buffer.Clear(); // 清空緩衝區，準備接收下一行
            }
            // 注意：處理不同平台的換行符 (如 \r\n) 可能需要更複雜的邏輯
            // 這個簡單實現假設 \n 作為換行標誌
        }
    }

    // 覆寫 Write 方法 (接收字串)
    public override void Write(string value)
    {
        if (value == null) return; // 避免處理 null 字串

        lock (_lock) // 加鎖
        {
            // 將整個字串添加到緩衝區
            _buffer.Append(value);

            // 如果字串以換行符結束，處理最後一行並清空緩衝區
            if (value.EndsWith(Environment.NewLine)) // 檢查標準換行符
            {
                ProcessLine(_buffer.ToString());
                _buffer.Clear();
            }
            else if (value.EndsWith("\n")) // 檢查單個換行符
            {
                ProcessLine(_buffer.ToString());
                _buffer.Clear();
            }
            // 如果不以換行符結束，則文字還沒完整，留在緩衝區等待更多輸出
        }
    }

    // 覆寫 WriteLine 方法 (通常直接在這裡捕獲一整行)
    // 這是一個更簡單的捕獲整行的方法
    public override void WriteLine(string value)
    {
        // 處理傳入的整行文字
        ProcessLine(value);
    }


    // 處理一整行文字的方法
    private void ProcessLine(string line)
    {
        // 觸發事件，將捕獲到的行傳遞出去
        // 使用 ?.Invoke 安全地觸發事件，即使沒有訂閱者也不會崩潰
        LineReceived?.Invoke(this, line);
    }

    // 在應用程式關閉時需要呼叫 Flush() 和 Dispose()
    public override void Flush()
    {
        // 清理任何剩餘在緩衝區的文字 (如果應用程式結束前有未完成的行)
        lock (_lock)
        {
            if (_buffer.Length > 0)
            {
                ProcessLine(_buffer.ToString());
                _buffer.Clear();
            }
        }
        base.Flush(); // 呼叫基類的 Flush
    }

    // 在應用程式結束時呼叫 Dispose()
    protected override void Dispose(bool disposing)
    {
        // 清理任何未處理的輸出
        if (disposing)
        {
            Flush();
        }
        base.Dispose(disposing);
    }
}