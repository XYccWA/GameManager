using System.Windows;
using System.Windows.Controls;

namespace GameManager
{
    public class GameItemTemplateSelector : DataTemplateSelector
    {
        public DataTemplate GameTemplate { get; set; }
        public DataTemplate AddTemplate { get; set; }

        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (item is Models.GameItem)
                return GameTemplate;
            return AddTemplate;
        }
    }
}
