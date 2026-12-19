using Provident.Foundations.WinForm.Dialogs;

namespace NetDb.Management.Studio.Controls
{
    /// <summary>
    /// Provides a dialog for finding text.
    /// </summary>
    public partial class TextFindDialog : ProvidentDialogBase
    {
        #region Private Member Declarations

        private RichTextBox? _textBoxReference;
        #endregion

        #region Constructor / Dispose Methods


        public TextFindDialog()
        {
            InitializeComponent();
        }
        public TextFindDialog(SqlSyntaxEditor syntaxEditor)
        {
            InitializeComponent();
            _textBoxReference = (RichTextBox)syntaxEditor;
        }

        #endregion

        #region Protected Method Overrides
        protected override void AssignEventHandlers()
        {
            FindNextButton.Click += HandleFindNextClicked;
            FindPreviousButton.Click += HandleFindPreviousClicked;
            CloseButton.Click += HandleClosedClick;

            SearchText.TextChanged += HandleGenericControlChange;
            MatchCaseCheck.CheckedChanged += HandleGenericControlChange;
            MatchWordCheck.CheckedChanged += HandleGenericControlChange;

            SearchText.KeyPress += HandleSearchKeyPress;
        }

        protected override void RemoveEventHandlers()
        {
            FindNextButton.Click -= HandleFindNextClicked;
            FindPreviousButton.Click -= HandleFindPreviousClicked;
            CloseButton.Click -= HandleClosedClick;

            SearchText.TextChanged -= HandleGenericControlChange;
            MatchCaseCheck.CheckedChanged -= HandleGenericControlChange;
            MatchWordCheck.CheckedChanged -= HandleGenericControlChange;

            SearchText.KeyPress -= HandleSearchKeyPress;
        }
        protected override void SetDisplayState()
        {
            bool canSearch = _textBoxReference is not null && SearchText.Text.Length > 0;

            FindNextButton.Enabled = canSearch;
            FindPreviousButton.Enabled = canSearch;

        }
        protected override void SetPreLoadState()
        {
            Cursor = Cursors.WaitCursor;
            Opacity = 0.5;
            SearchText.Enabled = false;
            FindNextButton.Enabled = false;
            FindPreviousButton.Enabled = false;
            CloseButton.Enabled = false;
            MatchCaseCheck.Enabled = false;
            MatchWordCheck.Enabled = false;
            Application.DoEvents();
            SuspendLayout();

        }
        protected override void SetPostLoadState()
        {
            Cursor = Cursors.Default;
            Opacity = 1;
            SearchText.Enabled = true;
            FindNextButton.Enabled = true;
            FindPreviousButton.Enabled = true;
            CloseButton.Enabled = true;
            MatchCaseCheck.Enabled = true;
            MatchWordCheck.Enabled = true;
            ResumeLayout();
        }
        #endregion


        #region PRivate Event Handlers
        private void HandleFindNextClicked(object? sender, EventArgs e)
        {
            SetPreLoadState();
            try
            {
                FindText(SearchText.Text, MatchCaseCheck.Checked, MatchWordCheck.Checked, true);
            }
            finally
            {
                SetPostLoadState();
                SetState();
            }
        }
        private void HandleFindPreviousClicked(object? sender, EventArgs e)
        {
            SetPreLoadState();
            try
            {
                FindText(SearchText.Text, MatchCaseCheck.Checked, MatchWordCheck.Checked, false);
            }
            finally
            {
                SetPostLoadState();
                SetState();
            }
        }
        private void HandleSearchKeyPress(object? sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == 13)
            {
                e.Handled = true;
                SearchText.Focus();
                HandleFindNextClicked(sender, EventArgs.Empty);
                SearchText.Focus();
            }
        }
        private void HandleClosedClick(object? sender, EventArgs e)
        {
            SetPreLoadState();
            Close();
        }

        #endregion

        #region Private Methods / Functions
        private void FindText(string searchText, bool matchCase, bool wordOnly, bool forward)
        {
            if (_textBoxReference is null || searchText.Length == 0)
            {
                return;
            }

            RichTextBoxFinds options = RichTextBoxFinds.None;
            if (matchCase)
            {
                options |= RichTextBoxFinds.MatchCase;
            }

            if (wordOnly)
            {
                options |= RichTextBoxFinds.WholeWord;
            }

            int result = FindMatch(_textBoxReference, searchText, options, forward);
            if (result == -1)
            {
                ShowMessage("Find Text", "The search text could not be found.");
            }
            else
            {
                _textBoxReference.ScrollToCaret();
            }
        }

        private static int FindMatch(RichTextBox textBox, string searchText, RichTextBoxFinds options, bool forward)
        {
            int start = textBox.SelectionStart;
            if (!forward)
            {
                return start == 0 ? -1 : textBox.Find(searchText, 0, start, options | RichTextBoxFinds.Reverse);
            }

            start += textBox.SelectionLength;
            return start >= textBox.TextLength ? -1 : textBox.Find(searchText, start, textBox.TextLength, options);
        }
        #endregion

        #region 
        #endregion

        #region 
        #endregion

        #region 
        #endregion

    }
}
