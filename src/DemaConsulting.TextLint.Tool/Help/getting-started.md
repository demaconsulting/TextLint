---
# textlint:ignore wrold
title: Getting started
summary: Install textlint, check your files, and find the other topics.
aliases:
  - start
  - quickstart
  - examples
  - install
tags:
  - tutorial
order: 1
see-also:
  - command-line
  - configuration
  - self-validation
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.TextLint.Tool
  - name: ci-steps
    kind: snippet
    language: yaml
    save-as: ci-steps.yaml
    description: GitHub Actions steps that set up .NET and run the tool.
    content: |
      - name: Check out the repository
        uses: actions/checkout@v4
      - name: Set up .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.x
      - name: Restore the local .NET tools
        run: dotnet tool restore
      - name: Check spelling with {{tool}}
        run: dotnet {{tool}}
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: check
    kind: command
    language: shell
    description: Check the files that .textlint.yaml selects.
    content: '{{tool}}'
    expect: 'Checked 1 file(s): 0 issue(s)'
  - name: typo
    kind: command
    language: shell
    description: Check a file that has a typo. Exits 1.
    content: '{{tool}} notes.txt'
    exit: 1
    expect: "notes.txt(1,7): error: Unknown word 'wrold'"
  - name: validate
    kind: command
    language: shell
    description: Run the built-in self-tests. Exits 0 when every test passes.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the settings file.
    content: '{{tool}} help configuration'
    expect: 'ignorePaths'
---
{{tool}} checks the spelling of source code and documentation. It reads
`.textlint.yaml` and the files that it selects, and writes only the files
that --log and --results name (creating their folders); --validate uses a
temporary folder.

1. Install it in your repository as a local tool. Installing needs a .NET
   SDK, and running it needs the .NET 10 runtime, which the .NET 10 SDK
   includes. A local tool runs as `dotnet {{tool}}`, as in every command
   below:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.TextLint.Tool
   ```

2. Put `.textlint.yaml` in the root folder of the repository. It selects the
   files to check and lists the words of the project (more in
   [[configuration]]).

3. Check the files that the settings select. The run exits 0 when it finds
   nothing:

   ```shell
   dotnet {{tool}}
   ```

   Each issue prints one line `file(line,column): error: message`, then a
   summary line follows and the exit code is 1 (what is checked:
   [[spell-checking]]).

4. Prove that the installed tool works with its built-in self-tests (more in
   [[self-validation]]):

   ```shell
   dotnet {{tool}} --validate
   ```

Print any topic with `dotnet {{tool}} help TOPIC`, find one with
`dotnet {{tool}} help --search WORDS`, and add --json to get any help answer
as JSON.

The other topics write commands as `{{tool}} ...`, the global form; with a
local tool, start them with `dotnet {{tool}}`.

## Install details

Skip `dotnet new tool-manifest` when `.config/dotnet-tools.json` already
exists, and commit that file. In GitHub Actions, set up .NET 10 with
actions/setup-dotnet, run `dotnet tool restore`, and then run
`dotnet {{tool}}` (full steps: [[#ci-steps]]).

For one machine, install it globally and run it as {{tool}}, without the
`dotnet` prefix:

```shell
dotnet tool install -g DemaConsulting.TextLint.Tool
```

This help describes {{tool}} {{version}}.
