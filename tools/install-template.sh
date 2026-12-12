#!/bin/bash
# Packs the mod template (tools/ModTemplate) as the NuGet package Triforge.Templates (tools/TemplatePack, into
# local/templates) and installs it for dotnet new and Visual Studio's New project (in place of an older install).
# Visual Studio sees it once restarted.
R=$(cd "$(dirname "$0")/.." && pwd)
cd "$R" || exit 1
rm -rf local/templates
# a version of its own each time: Visual Studio keeps a template's picture until its package changes version
dotnet pack tools/TemplatePack -c Release -o local/templates -v q -nologo -p:Version=1.0.0-dev.$(date +%Y%m%d%H%M%S) || exit 1
dotnet new uninstall "$(cygpath -w "$R/tools/ModTemplate")" > /dev/null 2>&1
dotnet new uninstall Triforge.Templates > /dev/null 2>&1
dotnet new install local/templates/Triforge.Templates.*.nupkg || exit 1
