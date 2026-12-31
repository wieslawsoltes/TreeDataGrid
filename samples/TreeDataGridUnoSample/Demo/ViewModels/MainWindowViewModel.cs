using TreeDataGridDemo.ViewModels;

namespace TreeDataGridUnoSample.Demo.ViewModels
{
    /// <summary>Uno counterpart of the Avalonia demo's MainWindowViewModel.</summary>
    internal class MainWindowViewModel
    {
        private DeclarativeShowcasePageViewModel? _declarativeShowcase;
        private DisabledCellsPageViewModel? _disabledCells;
        private CountriesPageViewModel? _countries;
        private CountriesPageViewModel? _findDisplayedRowIndex;
        private CountriesPageViewModel? _bringIntoViewNonUniformRows;
        private FilesPageViewModel? _files;
        private WikipediaPageViewModel? _wikipedia;
        private DragDropPageViewModel? _dragDrop;
        private PeopleXamlPageViewModel? _peopleXaml;
        private TemplateColumnBugPageViewModel? _templateColumnBug;

        public DeclarativeShowcasePageViewModel DeclarativeShowcase
        {
            get => _declarativeShowcase ??= new DeclarativeShowcasePageViewModel();
        }

        public DisabledCellsPageViewModel DisabledCells
        {
            get => _disabledCells ??= new DisabledCellsPageViewModel();
        }

        public CountriesPageViewModel Countries
        {
            get => _countries ??= new CountriesPageViewModel();
        }

        public CountriesPageViewModel FindDisplayedRowIndex
        {
            get => _findDisplayedRowIndex ??= new CountriesPageViewModel();
        }

        public CountriesPageViewModel BringIntoViewNonUniformRows
        {
            get => _bringIntoViewNonUniformRows ??= new CountriesPageViewModel(useVariableHeightRows: true);
        }

        public PeopleXamlPageViewModel PeopleXaml
        {
            get => _peopleXaml ??= new PeopleXamlPageViewModel();
        }

        public TemplateColumnBugPageViewModel TemplateColumnBug
        {
            get => _templateColumnBug ??= new TemplateColumnBugPageViewModel();
        }

        public FilesPageViewModel Files
        {
            get => _files ??= new FilesPageViewModel();
        }

        public WikipediaPageViewModel Wikipedia
        {
            get => _wikipedia ??= new WikipediaPageViewModel();
        }

        public DragDropPageViewModel DragDrop
        {
            get => _dragDrop ??= new DragDropPageViewModel();
        }
    }
}
