# `TreeDataGrid.A` Installation

- Add the `TreeDataGrid.A` NuGet package to your UI project.
- Add its theme to `App.axaml` (the `StyleInclude` in the following markup):

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="AvaloniaApplication.App">
  <Application.Styles>
    <FluentTheme/>
    <StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml"/>
  </Application.Styles>
</Application>
```

`TreeDataGrid.A` ships `TreeDataGrid.A.dll` under the `TreeDataGrid.Controls.A` root namespace and depends on the matching `TreeDataGrid.Core` package. See [Build and Package](build-and-package.md) for package and assembly details.
