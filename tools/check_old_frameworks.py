#!/usr/bin/env python3
"""
Checks that MCGalaxy still compiles for old .NET Framework versions, the way upstream MCGalaxy
supports them, so the server keeps running on older systems.

  python3 tools/check_old_frameworks.py

Needs the .NET SDK (any recent version, e.g. 8) and internet access the first time, to download
Microsoft's official .NET Framework reference assemblies from NuGet. Works on Linux, macOS and
Windows; nothing is installed system-wide and nothing is written inside the repository (the test
projects are built in a temporary folder that is deleted afterwards).

What it checks, using each project's own file list from its .csproj:
  * MCGalaxy_.dll  against .NET Framework 4.0 with the C# 4 compiler (Visual Studio 2010 level)
  * MCGalaxy_.dll  against .NET Framework 2.0 with the NET_20 symbol (upstream's 2.0 build mode)
  * MCGalaxy.exe   (desktop app) and MCGalaxyCLI.exe (console) against .NET Framework 4.0, C# 4

Common causes of failure: using Func<...>/Action<...,...> or LINQ (not in .NET 2.0 - declare a
named delegate instead), or newer C# syntax such as $"..." strings, ?. or => members.
Exit code is 1 if any check fails.
"""
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
REFS_PACKAGE = '<PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies" Version="1.0.3" PrivateAssets="all" />'
ERROR = re.compile(r"([^\s/\\]+\.cs)\((\d+),\d+\): error (\w+): ([^\[]*)")


def compile_items(csproj):
    """Source files listed in an old-style .csproj, as absolute paths."""
    with open(csproj, encoding="utf-8-sig") as f:
        text = f.read()
    base = os.path.dirname(csproj)
    files = re.findall(r'<Compile Include="([^"]+)"', text)
    return [os.path.join(base, *f.split("\\")) for f in files]


def write_project(folder, tfm, lang, defines, refs, files, extra=""):
    os.makedirs(folder)
    items = "\n".join('    <Compile Include="%s" />' % f for f in files)
    references = "\n".join('    <Reference Include="%s" />' % r for r in refs)
    with open(os.path.join(folder, "check.csproj"), "w") as f:
        f.write("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>%s</TargetFramework>
    <OutputType>Library</OutputType>
    <AssemblyName>MCGalaxy_</AssemblyName>
    <LangVersion>%s</LangVersion>
    <DefineConstants>$(DefineConstants);%s</DefineConstants>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <EnableDefaultItems>false</EnableDefaultItems>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <DisableImplicitFrameworkReferences>true</DisableImplicitFrameworkReferences>
    <NoWarn>$(NoWarn);CS0618;CS0612;CS0168;CS0219;CS0414;CS0169;CS0649;CS0162;CS1591</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    %s
%s
%s
%s
  </ItemGroup>
</Project>
""" % (tfm, lang, defines, REFS_PACKAGE, references, extra, items))


def build(folder):
    """Returns (ok, sorted unique error lines, path of built dll or None)."""
    proc = subprocess.run(["dotnet", "build", "check.csproj", "-nologo", "-v", "q"],
                          cwd=folder, capture_output=True, text=True)
    errors = sorted({"%s:%s %s %s" % m for m in ERROR.findall(proc.stdout + proc.stderr)})
    dll = None
    for dirpath, _, names in os.walk(os.path.join(folder, "bin")):
        if "MCGalaxy_.dll" in names:
            dll = os.path.join(dirpath, "MCGalaxy_.dll")
    return proc.returncode == 0 and not errors, errors, dll


def main():
    if shutil.which("dotnet") is None:
        sys.exit("The .NET SDK is needed for this check: https://dot.net")

    core = compile_items(os.path.join(ROOT, "MCGalaxy", "MCGalaxy_.csproj"))
    mysql = '    <Reference Include="MySql.Data"><HintPath>%s</HintPath></Reference>' % os.path.join(ROOT, "MySql.Data.dll")
    english = ('    <EmbeddedResource Include="%s"><LogicalName>MCGalaxy.locale.en.lang</LogicalName></EmbeddedResource>'
               % os.path.join(ROOT, "locale", "en.lang"))

    failures = 0
    work = tempfile.mkdtemp(prefix="mcg-oldfx-")
    try:
        checks = [
            ("MCGalaxy_.dll  .NET 4.0, C# 4", "net40", "4", "", ["System", "System.Core", "System.Data"]),
            ("MCGalaxy_.dll  .NET 2.0 (NET_20)", "net20", "4", "NET_20", ["System", "System.Data"]),
        ]
        core40_dll = None
        for i, (label, tfm, lang, defines, refs) in enumerate(checks):
            folder = os.path.join(work, "core%d" % i)
            write_project(folder, tfm, lang, defines, refs, core, mysql + "\n" + english)
            ok, errors, dll = build(folder)
            if tfm == "net40":
                core40_dll = dll
            failures += report(label, ok, errors)

        if core40_dll is None:
            print("skipped  desktop/console apps (the .NET 4.0 library didn't build)")
        else:
            lib = '    <Reference Include="MCGalaxy_"><HintPath>%s</HintPath></Reference>' % core40_dll
            apps = [
                ("MCGalaxy.exe   desktop app, .NET 4.0, C# 4", os.path.join(ROOT, "GUI", "MCGalaxyGUI.csproj"), "",
                 ["System", "System.Data", "System.Drawing", "System.Xml", "System.Windows.Forms"]),
                ("MCGalaxyCLI.exe console, .NET 4.0, C# 4", os.path.join(ROOT, "CLI", "MCGalaxyCLI.csproj"), "CLI",
                 ["System", "System.Data"]),
            ]
            for i, (label, csproj, defines, refs) in enumerate(apps):
                folder = os.path.join(work, "app%d" % i)
                write_project(folder, "net40", "4", defines, refs, compile_items(csproj), lib)
                ok, errors, _ = build(folder)
                failures += report(label, ok, errors)
    finally:
        shutil.rmtree(work, ignore_errors=True)

    print("all old-framework checks passed" if not failures else "%d check(s) failed" % failures)
    return 1 if failures else 0


def report(label, ok, errors):
    print("%s  %s" % ("ok      " if ok else "FAILED  ", label))
    for e in errors[:40]:
        print("           " + e.strip())
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
