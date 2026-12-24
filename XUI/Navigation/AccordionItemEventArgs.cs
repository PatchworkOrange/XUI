namespace XUI.Navigation;

public class AccordionItemEventArgs(XAccordionItem item) : EventArgs
{
    public XAccordionItem Item { get; } = item;
}
