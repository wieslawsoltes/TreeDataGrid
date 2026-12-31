---
title: "TreeDataGrid"
layout: simple
og_type: website
---

<div class="tdg-hero">
  <div class="tdg-eyebrow"><i class="bi bi-grid-3x3-gap-fill" aria-hidden="true"></i> Independent Control Library for Uno Platform, WinUI 3, and Avalonia®</div>
  <h1>TreeDataGrid</h1>

  <p class="lead"><strong>TreeDataGrid</strong> combines DataGrid-style columns with hierarchical row expansion for <strong>Uno Platform</strong>, <strong>WinUI 3</strong>, and <strong>Avalonia®</strong>, backed by a shared framework-neutral core (<code>TreeDataGrid.Abstractions</code>). Designed for large data sets, strong typing, and predictable MVVM workflows.</p>

  <div class="tdg-hero-actions">
    <a class="btn btn-primary btn-lg" href="articles/uno"><i class="bi bi-rocket-takeoff" aria-hidden="true"></i> Uno Platform &amp; WinUI 3</a>
    <a class="btn btn-outline-secondary btn-lg" href="articles/getting-started/overview"><i class="bi bi-signpost-split" aria-hidden="true"></i> Getting Started</a>
    <a class="btn btn-outline-secondary btn-lg" href="api"><i class="bi bi-braces" aria-hidden="true"></i> Browse API</a>
    <a class="btn btn-outline-secondary btn-lg" href="https://github.com/wieslawsoltes/TreeDataGrid"><i class="bi bi-github" aria-hidden="true"></i> GitHub</a>
  </div>
</div>

## NuGet Packages

| Package | Platform / Target | Root Namespace | Version | Downloads |
|---|---|---|---|---|
| [`TreeDataGrid.Uno`](https://www.nuget.org/packages/TreeDataGrid.Uno/) | **Uno Platform** 7.0+ (Skia Desktop, WebAssembly, Windows App SDK) | `TreeDataGrid.Controls.Uno` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.Uno.svg)](https://www.nuget.org/packages/TreeDataGrid.Uno/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.Uno.svg)](https://www.nuget.org/packages/TreeDataGrid.Uno/) |
| [`TreeDataGrid.WinUI`](https://www.nuget.org/packages/TreeDataGrid.WinUI/) | **WinUI 3** (Windows App SDK) | `TreeDataGrid.Controls.Uno` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.WinUI.svg)](https://www.nuget.org/packages/TreeDataGrid.WinUI/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.WinUI.svg)](https://www.nuget.org/packages/TreeDataGrid.WinUI/) |
| [`TreeDataGrid.A`](https://www.nuget.org/packages/TreeDataGrid.A/) | **Avalonia®** 12.2+ | `TreeDataGrid.Controls.A` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.A.svg)](https://www.nuget.org/packages/TreeDataGrid.A/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.A.svg)](https://www.nuget.org/packages/TreeDataGrid.A/) |
| [`TreeDataGrid.Abstractions`](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) | **Shared Core** (Framework-neutral ViewModels) | `TreeDataGrid.Abstractions` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.Abstractions.svg)](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.Abstractions.svg)](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) |

## Start Here

<div class="tdg-link-grid">
  <a class="tdg-link-card" href="articles/uno">
    <span class="tdg-link-card-title"><i class="bi bi-layers" aria-hidden="true"></i> Uno Platform &amp; WinUI 3</span>
    <p>Install <code>TreeDataGrid.Uno</code> / <code>TreeDataGrid.WinUI</code> for Skia Desktop, WebAssembly, and Windows App SDK.</p>
  </a>
  <a class="tdg-link-card" href="articles/getting-started/installation">
    <span class="tdg-link-card-title"><i class="bi bi-download" aria-hidden="true"></i> Installation</span>
    <p>Package setup and theme requirements for Uno Platform, WinUI 3, and Avalonia®.</p>
  </a>
  <a class="tdg-link-card" href="articles/getting-started/quickstart-flat">
    <span class="tdg-link-card-title"><i class="bi bi-table" aria-hidden="true"></i> Quickstart (Flat)</span>
    <p>Build a flat row-source TreeDataGrid with declarative XAML or typed code columns.</p>
  </a>
  <a class="tdg-link-card" href="articles/getting-started/quickstart-hierarchical">
    <span class="tdg-link-card-title"><i class="bi bi-diagram-3" aria-hidden="true"></i> Quickstart (Hierarchical)</span>
    <p>Create parent-child rows with expand/collapse behavior across all supported frameworks.</p>
  </a>
</div>

## Documentation Sections

<div class="tdg-link-grid tdg-link-grid--wide">
  <a class="tdg-link-card" href="articles/uno">
    <span class="tdg-link-card-title"><i class="bi bi-window-stack" aria-hidden="true"></i> Uno Platform &amp; WinUI 3</span>
    <p>Platform targets, implicit XAML namespaces, trimming/WebAssembly, custom columns, and WinUI 3 notes.</p>
  </a>
  <a class="tdg-link-card" href="articles/concepts">
    <span class="tdg-link-card-title"><i class="bi bi-lightbulb" aria-hidden="true"></i> Concepts</span>
    <p>Shared <code>TreeDataGrid.Abstractions</code> architecture, indexing, row/cell structure, and selection models.</p>
  </a>
  <a class="tdg-link-card" href="articles/guides">
    <span class="tdg-link-card-title"><i class="bi bi-journal-code" aria-hidden="true"></i> Guides</span>
    <p>Scenario-driven recipes for columns, editing, sorting, selection, drag/drop, and styling.</p>
  </a>
  <a class="tdg-link-card" href="articles/xaml">
    <span class="tdg-link-card-title"><i class="bi bi-filetype-xaml" aria-hidden="true"></i> XAML Usage</span>
    <p>Declarative columns, theme usage, template resource keys, and customization for Uno Platform and Avalonia®.</p>
  </a>
  <a class="tdg-link-card" href="articles/advanced">
    <span class="tdg-link-card-title"><i class="bi bi-speedometer2" aria-hidden="true"></i> Advanced</span>
    <p>Performance, virtualization, custom element factories, diagnostics, and typed binding patterns.</p>
  </a>
  <a class="tdg-link-card" href="articles/reference">
    <span class="tdg-link-card-title"><i class="bi bi-collection" aria-hidden="true"></i> Reference</span>
    <p>Package identities, Uno Platform, Abstractions, and Avalonia® namespace maps, and licensing.</p>
  </a>
  <a class="tdg-link-card" href="api">
    <span class="tdg-link-card-title"><i class="bi bi-braces-asterisk" aria-hidden="true"></i> API Documentation</span>
    <p>Generated .NET API reference for <code>TreeDataGrid.Uno</code>, <code>TreeDataGrid.Abstractions</code>, and <code>TreeDataGrid.A</code>.</p>
  </a>
</div>

## Repository

- Source code and issues: [github.com/wieslawsoltes/TreeDataGrid](https://github.com/wieslawsoltes/TreeDataGrid)
