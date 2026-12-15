using System.ComponentModel;
using System.Windows;
using Halloagen.Agent;

namespace Halloagen.App;

public partial class ApprovalDialog : Window
{
    private TaskCompletionSource<ApprovalDecision> _decisionSource = null!;

    public ApprovalDialog() => InitializeComponent();

    /// <summary>Shows the dialog and returns the user's decision. Must be called on the UI thread.</summary>
    public Task<ApprovalDecision> ShowDecisionAsync(ApprovalRequest request, Window owner)
    {
        _decisionSource = new TaskCompletionSource<ApprovalDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        TitleText.Text = request.ToolName;
        ReasonText.Text = request.Reason;
        ArgumentsText.Text = request.ArgumentsDisplay;
        Owner = owner;
        ShowActivated = true;
        Show();
        Activate();
        return _decisionSource.Task;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _decisionSource.TrySetResult(ApprovalDecision.Denied);
        base.OnClosing(e);
    }

    private void Approve_Click(object sender, RoutedEventArgs e) => CloseWith(ApprovalDecision.Approved);
    private void Deny_Click(object sender, RoutedEventArgs e) => CloseWith(ApprovalDecision.Denied);
    private void CancelTask_Click(object sender, RoutedEventArgs e) => CloseWith(ApprovalDecision.CancelTask);

    private void CloseWith(ApprovalDecision decision)
    {
        _decisionSource.TrySetResult(decision);
        Close();
    }
}
