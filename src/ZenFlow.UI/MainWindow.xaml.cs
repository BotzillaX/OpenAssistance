using System.Windows;
using System.Windows.Input;
using System.Collections.Specialized;
using System.Windows.Controls;
using System.Windows.Media;

namespace ZenFlow.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        
        // Auto-scroll logic
        ((INotifyCollectionChanged)ChatListView.Items).CollectionChanged += (s, e) => 
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                if (ChatListView.Items.Count > 0)
                {
                    // Scroll to the last item
                    var lastItem = ChatListView.Items[ChatListView.Items.Count - 1];
                    ChatListView.ScrollIntoView(lastItem);
                }
            }
        };
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            this.DragMove();
    }
}