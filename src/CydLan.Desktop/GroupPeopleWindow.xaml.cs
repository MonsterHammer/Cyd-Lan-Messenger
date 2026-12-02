using System.Windows;
using CydLan.Core;

namespace CydLan.Desktop;

/// <summary>Picks people for a new group chat, or people to add to an existing one.</summary>
public partial class GroupPeopleWindow : Window
{
    public sealed class Choice(Peer peer) : Observable
    {
        private bool selected;
        public Peer Peer { get; } = peer;
        public bool Selected { get => selected; set => Set(ref selected, value); }
    }
    private readonly List<Choice> choices;
    public string GroupName => NameBox.Text.Trim();
    public IReadOnlyList<string> SelectedIds => choices.Where(c => c.Selected).Select(c => c.Peer.Id).ToList();

    public GroupPeopleWindow(MainViewModel model, string heading, IEnumerable<string> exclude, bool askName, string? confirmLabel = null)
    {
        InitializeComponent();
        PopupHost.EnableDrag(this, TitleBar);
        Title = heading;
        HeadingText.Text = heading; ConfirmButton.Content = confirmLabel ?? (askName ? "Create" : "Add");
        NamePanel.Visibility = askName ? Visibility.Visible : Visibility.Collapsed;
        var skip = exclude.ToHashSet();
        // Online people first; invitations and forwards only reach people who are online.
        choices = model.Peers.Where(p => !skip.Contains(p.Id)).OrderByDescending(p => p.Online).ThenBy(p => p.Name).Select(p => new Choice(p)).ToList();
        ApplyFilter();
        Loaded += (_, _) => { if (!askName) SearchBox.Focus(); };
    }
    /// <summary>Filters visible people programmatically (tests).</summary>
    public void SetSearch(string query) => SearchBox.Text = query;
    /// <summary>Selects people programmatically (tests).</summary>
    public void Select(params string[] ids) { foreach (var c in choices) c.Selected = ids.Contains(c.Peer.Id); }
    private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => ApplyFilter();
    private void ApplyFilter()
    {
        string query = SearchBox.Text.Trim();
        SearchPlaceholder.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        var filtered = query.Length == 0
            ? choices
            : choices.Where(c =>
                c.Peer.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                c.Peer.Address.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        PeopleList.ItemsSource = filtered;
        if (query.Length > 0)
        {
            EmptyText.Text = "No matches";
            EmptyText.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            EmptyText.Text = "No one else is online";
            EmptyText.Visibility = choices.Any(c => c.Peer.Online) ? Visibility.Collapsed : Visibility.Visible;
        }
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedIds.Count == 0) return;
        DialogResult = true;
    }
}
