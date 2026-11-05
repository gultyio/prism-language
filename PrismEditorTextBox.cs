namespace FilePort;

internal sealed class PrismEditorTextBox : RichTextBox
{
    private const int IndentWidth = 5;

    public PrismEditorTextBox()
    {
        AcceptsTab = true;
        DetectUrls = false;
        HideSelection = false;
        ReadOnly = false;
        ScrollBars = RichTextBoxScrollBars.Both;
        WordWrap = false;
        SelectionColor = Color.White;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Control && !e.Alt)
        {
            InsertIndentedNewLine();
            e.SuppressKeyPress = true;
            return;
        }

        if (e.KeyCode == Keys.Tab && !e.Control && !e.Alt)
        {
            if (e.Shift)
            {
                DecreaseIndent();
            }
            else
            {
                SelectedText = new string(' ', IndentWidth);
            }
            e.SuppressKeyPress = true;
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (e.KeyChar == '}' && TryCloseIndentedBlock())
        {
            e.Handled = true;
            return;
        }

        base.OnKeyPress(e);
    }

    private void InsertIndentedNewLine()
    {
        var caret = SelectionStart;
        var lineStart = GetFirstCharIndexOfCurrentLine();
        if (lineStart < 0)
        {
            lineStart = 0;
        }

        var beforeCaret = Text.Substring(lineStart, caret - lineStart);
        var indentLength = beforeCaret.TakeWhile(character => character is ' ' or '\t').Count();
        var indentation = beforeCaret[..indentLength];
        var content = beforeCaret.TrimEnd();

        if (StartsPrismBlock(content))
        {
            indentation += new string(' ', IndentWidth);
        }

        SelectedText = Environment.NewLine + indentation;
    }

    private static bool StartsPrismBlock(string line)
    {
        if (line.Length == 0)
        {
            return false;
        }

        return line.EndsWith('{')
            || line.StartsWith("h.func.definefunc;", StringComparison.OrdinalIgnoreCase)
            || line.StartsWith("c.create.new.type(", StringComparison.OrdinalIgnoreCase);
    }

    private bool TryCloseIndentedBlock()
    {
        var caret = SelectionStart;
        var lineStart = GetFirstCharIndexOfCurrentLine();
        if (lineStart < 0 || caret < lineStart)
        {
            return false;
        }

        var beforeCaret = Text.Substring(lineStart, caret - lineStart);
        if (beforeCaret.Any(character => character is not (' ' or '\t')))
        {
            return false;
        }

        SelectionStart = lineStart;
        SelectionLength = beforeCaret.Length;
        SelectedText = "}";
        return true;
    }

    private void DecreaseIndent()
    {
        var selectionStart = SelectionStart;
        var lineStart = GetFirstCharIndexOfCurrentLine();
        if (lineStart < 0)
        {
            return;
        }

        var firstContentIndex = lineStart;
        while (firstContentIndex < TextLength
               && Text[firstContentIndex] is ' ' or '\t'
               && firstContentIndex < selectionStart)
        {
            firstContentIndex++;
        }

        if (firstContentIndex == lineStart)
        {
            return;
        }

        var removeLength = Text[firstContentIndex - 1] == '\t'
            ? 1
            : Math.Min(IndentWidth, firstContentIndex - lineStart);
        Select(lineStart, removeLength);
        SelectedText = "";
    }
}
