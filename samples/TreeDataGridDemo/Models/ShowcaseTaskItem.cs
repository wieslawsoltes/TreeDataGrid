using ReactiveUI;

namespace TreeDataGridDemo.Models
{
    internal sealed class ShowcaseCategoryInfo
    {
        public ShowcaseCategoryInfo(string name, int priority)
        {
            Name = name;
            Priority = priority;
        }

        public string Name { get; }
        public int Priority { get; }
    }

    internal sealed class ShowcaseTaskItem : ReactiveObject
    {
        private bool _isPinned;
        private int _progress;
        private string _owner;

        public ShowcaseTaskItem(
            int id,
            string title,
            string owner,
            ShowcaseCategoryInfo category,
            int progress,
            bool isPinned)
        {
            Id = id;
            Title = title;
            _owner = owner;
            Category = category;
            _progress = progress;
            _isPinned = isPinned;
        }

        public int Id { get; }
        public string Title { get; }
        public ShowcaseCategoryInfo Category { get; }

        public string Owner
        {
            get => _owner;
            set => this.RaiseAndSetIfChanged(ref _owner, value);
        }

        public int Progress
        {
            get => _progress;
            set => this.RaiseAndSetIfChanged(ref _progress, value);
        }

        public bool IsPinned
        {
            get => _isPinned;
            set => this.RaiseAndSetIfChanged(ref _isPinned, value);
        }
    }
}
