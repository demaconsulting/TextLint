---
# textlint:ignore Zorblax
title: Dictionaries and project words
summary: Choose the language, and add the words of your project.
aliases:
  - dictionary
  - words
  - language
  - terms
  - custom-words
tags:
  - reference
order: 4
see-also:
  - configuration
  - spell-checking
examples:
  - name: project-word
    kind: command
    language: shell
    description: Zorblax is accepted, because .textlint.yaml lists it.
    content: '{{tool}} guide.md'
    expect: '0 issue(s)'
  - name: british
    kind: command
    language: shell
    description: Check American text with the British dictionary. Exits 1.
    content: '{{tool}} --language en-GB guide.md'
    exit: 1
    expect: "Unknown word 'favorite'"
  - name: flagged
    kind: command
    language: shell
    description: A flagged word is reported with its suggestion. Exits 1.
    content: '{{tool}} notes.txt'
    exit: 1
    expect: "Flagged word 'utilize'; suggestions: use"
---
The dictionaries are embedded in the tool, so it needs no data files. Choose
the language with the `language` setting or --language, and add the words
of your project to `words`.

- American English: `en` or `en-US`, the default.
- British English: `en-GB`, with the -ise spellings only.
- Technical terms: software terms, companies, file types, licenses, fonts, programming languages, and tools. They are
  known in every language.

`language: en-US, en-GB` accepts both spellings. Names are not
case-sensitive, and any other language is an error. --language wins over
the settings and the overrides. This check of an American text with the
British dictionary reports `favorite` and exits 1:

```shell
{{tool}} --language en-GB guide.md
```

## Project words

- `words`: Accepted in any letter case. Add product names, people, and internal terms here (example:
  [[#project-word]]). An entry with digits or punctuation, such as `k8s`, matches the whole token.
- `ignoreWords`: Never reported, even when they are flagged.
- `flagWords`: Always reported. An entry in lower case matches any letter case, and `word->suggestion` adds a
  suggestion (example: [[#flagged]]).

A word is first looked up in `ignoreWords`, then in `flagWords`, and then
in `words` and the dictionaries. Words for some folders only go in an
override (more in [[configuration]]). A comment `textlint:words WORD ...`
adds words for one document only (more in [[spell-checking]]).

## Invalid entries

A blank entry, an entry with spaces, an entry with no letter or digit, and
an entry that starts with `!` (use `flagWords` instead) fail the load.

## Missing words

Custom dictionary files (`dictionaries`) are not supported; list the words
in `words`. A general technical term that the dictionaries lack can be
proposed in an issue at `https://github.com/demaconsulting/TextLint/issues`.
