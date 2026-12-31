using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace HDT.Plugins.Graveyard
{
    internal sealed class LegendaryIconRefresh
    {
        private struct State
        {
            internal object Source;
            internal int Count;
        }
        private readonly Dictionary<FrameworkElement, State> _states = new Dictionary<FrameworkElement, State>();
        private readonly Dictionary<System.Type, PropertyInfo> _properties = new Dictionary<System.Type, PropertyInfo>();
        private bool _refreshing;

        internal void Refresh(DependencyObject root)
        {
            if (_refreshing) return;
            _refreshing = true;
            try
            {
                var active = new HashSet<FrameworkElement>();
                Visit(root, active);
                var removed = new List<FrameworkElement>();
                foreach (var element in _states.Keys) if (!active.Contains(element)) removed.Add(element);
                foreach (var element in removed) _states.Remove(element);
            }
            finally { _refreshing = false; }
        }

        private void Visit(DependencyObject node, HashSet<FrameworkElement> active)
        {
            var element = node as FrameworkElement;
            var expression = element != null ? BindingOperations.GetBindingExpression(element, UIElement.VisibilityProperty) : null;
            if (expression != null && expression.ParentBinding.Path != null
                && expression.ParentBinding.Path.Path == "IsLegendaryIconVisible")
            {
                var source = expression.DataItem;
                if (source != null)
                {
                    PropertyInfo property;
                    if (!_properties.TryGetValue(source.GetType(), out property))
                    {
                        property = source.GetType().GetProperty("Count");
                        _properties[source.GetType()] = property;
                    }
                    var value = property != null ? property.GetValue(source, null) : null;
                    if (value is int)
                    {
                        int count = (int)value;
                        active.Add(element);
                        State previous;
                        if (!_states.TryGetValue(element, out previous)
                            || !ReferenceEquals(previous.Source, source) || previous.Count != count)
                        {
                            _states[element] = new State { Source = source, Count = count };
                            // HDT 1.60.8 omits this derived property's notification on Count changes.
                            expression.UpdateTarget();
                        }
                    }
                }
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                Visit(VisualTreeHelper.GetChild(node, i), active);
        }

        internal void Clear() { _states.Clear(); }
    }
}
