using System.ComponentModel;
using System.Runtime.InteropServices;
using Provident.Foundations.NetDb.Syntax;
using Provident.Foundations.WinForms.Controls.SyntaxEditors;

namespace NetDb.Management.Studio.Controls;

/// <summary>A SQL editor with syntax coloring and syntax-only validation.</summary>
public partial class SqlSyntaxEditor : SyntaxEditor
{
    private const int WmSetRedraw = 0x000B;
    private const int EmGetScrollPos = 0x04DD;
    private const int EmSetScrollPos = 0x04DE;
    private const int EmGetOleInterface = 0x043C;
    private const int TomSuspend = -9999995;
    private const int TomResume = -9999994;
    private static readonly Guid TextDocumentId = new("8CC497C0-A1DF-11CE-8098-00AA0047BE5D");
    private bool _coloring;

    /// <summary>Occurs when the editor zoom changes.</summary>
    public event EventHandler? ZoomChanged;

    /// <summary>Initializes a SQL editor.</summary>
    public SqlSyntaxEditor()
    {
        InitializeComponent();
    }

    /// <inheritdoc/>
    protected override bool UseNativeEditing => true;

    /// <summary>Validates SQL syntax without executing the script.</summary>
    public void ValidateSyntax(string sql) => SqlSyntax.Validate(sql);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control && !e.Alt)
        {
            float zoom = ZoomFactor;
            if (e.KeyCode is Keys.Add or Keys.Oemplus)
            {
                zoom += 0.1f;
            }
            else if (!e.Shift && e.KeyCode is Keys.Subtract or Keys.OemMinus)
            {
                zoom -= 0.1f;
            }
            else if (!e.Shift && e.KeyCode is Keys.D0 or Keys.NumPad0)
            {
                zoom = 1f;
            }
            else
            {
                base.OnKeyDown(e);
                return;
            }
            ZoomFactor = Math.Clamp(zoom, 0.5f, 3f);
            ZoomChanged?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        float zoom = ZoomFactor;
        base.OnMouseWheel(e);
        if (ZoomFactor != zoom)
        {
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_highlightTimer is not null && LicenseManager.UsageMode != LicenseUsageMode.Designtime)
        {
            _highlightTimer.Stop();
            _highlightTimer.Start();
        }
    }

    /// <inheritdoc/>
    protected override void OnSystemColorsChanged(EventArgs e)
    {
        base.OnSystemColorsChanged(e);
        if (_highlightTimer is not null && LicenseManager.UsageMode != LicenseUsageMode.Designtime)
        {
            _highlightTimer.Stop();
            _highlightTimer.Start();
        }
    }

    /// <inheritdoc/>
    protected override void OnTextChanged(EventArgs e)
    {
        if (_coloring)
        {
            return;
        }

        base.OnTextChanged(e);
        if (_highlightTimer is not null && LicenseManager.UsageMode != LicenseUsageMode.Designtime)
        {
            _highlightTimer.Stop();
            _highlightTimer.Start();
        }
    }

    private void HandleHighlightTimerTick(object? sender, EventArgs e)
    {
        _highlightTimer.Stop();
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        string text = Text;
        IReadOnlyList<SqlSyntaxToken> tokens = SqlSyntax.Tokenize(text);
        int start = SelectionStart;
        int length = SelectionLength;
        bool modified = Modified;
        NativePoint scroll = new NativePoint();
        using TextDocument document = new(Handle);
        document.SetUndoSuspended(true);
        SendMessage(Handle, EmGetScrollPos, IntPtr.Zero, ref scroll);
        SendMessage(Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
        _coloring = true;
        try
        {
            Select(0, text.Length);
            SelectionColor = ForeColor;
            foreach (SqlSyntaxToken token in tokens)
            {
                Color? color = SystemInformation.HighContrast ? null : token.Kind switch
                {
                    SqlSyntaxKind.Keyword => Color.FromArgb(0, 71, 171),
                    SqlSyntaxKind.Function => Color.FromArgb(105, 45, 145),
                    SqlSyntaxKind.String => Color.FromArgb(160, 45, 35),
                    SqlSyntaxKind.Comment => Color.FromArgb(35, 110, 65),
                    SqlSyntaxKind.Number => Color.FromArgb(0, 105, 90),
                    SqlSyntaxKind.Parameter => Color.FromArgb(0, 100, 145),
                    _ => null
                };
                if (color is not null)
                {
                    Select(token.Start, token.Length);
                    SelectionColor = color.Value;
                }
            }
        }
        finally
        {
            Select(start, length);
            Modified = modified;
            SendMessage(Handle, EmSetScrollPos, IntPtr.Zero, ref scroll);
            _coloring = false;
            SendMessage(Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
            Invalidate();
            document.SetUndoSuspended(false);
        }
    }

    private sealed class TextDocument : IDisposable
    {
        private IntPtr _document;
        private readonly UndoDelegate _undo;

        public TextDocument(IntPtr handle)
        {
            IntPtr ole = IntPtr.Zero;
            if (SendMessage(handle, EmGetOleInterface, IntPtr.Zero, ref ole) == IntPtr.Zero || ole == IntPtr.Zero)
            {
                throw new InvalidOperationException("The editor's text document is unavailable.");
            }

            try
            {
                Guid id = TextDocumentId;
                Marshal.ThrowExceptionForHR(Marshal.QueryInterface(ole, in id, out _document));
                IntPtr vtable = Marshal.ReadIntPtr(_document);
                // ITextDocument::Undo follows IUnknown, IDispatch, and 15 document methods.
                _undo = Marshal.GetDelegateForFunctionPointer<UndoDelegate>(Marshal.ReadIntPtr(vtable, 22 * IntPtr.Size));
            }
            catch
            {
                if (_document != IntPtr.Zero)
                {
                    Marshal.Release(_document);
                }

                throw;
            }
            finally
            {
                Marshal.Release(ole);
            }
        }

        public void SetUndoSuspended(bool suspended) =>
            Marshal.ThrowExceptionForHR(_undo(_document, suspended ? TomSuspend : TomResume, out _));

        public void Dispose()
        {
            if (_document != IntPtr.Zero)
            {
                Marshal.Release(_document);
                _document = IntPtr.Zero;
            }
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int UndoDelegate(IntPtr document, int count, out int actualCount);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X; public int Y;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, ref NativePoint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, ref IntPtr lParam);
}
