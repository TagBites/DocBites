# DocBites

[![Nuget](https://img.shields.io/nuget/v/DocBites.svg)](https://www.nuget.org/packages/DocBites/)
![.NET 10.0](https://img.shields.io/badge/.NET-10.0-512BD4)
[![License](https://img.shields.io/github/license/TagBites/DocBites)](https://github.com/TagBites/DocBites/blob/master/LICENSE)
[![Downloads](https://img.shields.io/nuget/dt/DocBites.svg)](https://www.nuget.org/packages/DocBites/)

**DocBites is a command line tool that turns compiled .NET assemblies into Markdown API documentation.** 

The source can be a file, a pattern, or a NuGet package identifier. Each member lists the target frameworks it is available in.

[Try it online](https://tagbites.com/docbites/demo/) - type a NuGet package name to generate the documentation.  
Or call the free [API service](https://tagbites.com/docbites/api-service/) from a workflow to build and download it as a `.zip` file.

## Install

```
dotnet tool install -g DocBites
```

Targets `net10.0`. The command is `docbites`.

## Usage

```
docbites bin/Release/*/TagBites.IO.dll -o docs/api
```

The output directory receives `index.md` and one page per public type:

```
docs/api/index.md
docs/api/tagbites.io.directorylink.md
docs/api/tagbites.io.filelink.md
docs/api/tagbites.io.filesystem.md
...
```

`index.md` lists namespaces with a table of its members, each with its summary.  
`[TypeFullName].md` contains summary, signature, inheritance chain, target frameworks, and every member with its parameters, result type and exceptions.

## Options

| Option                    | Default    | Meaning                                                                             |
| ------------------------- | ---------- | ----------------------------------------------------------------------------------- |
| `<input>...`              |            | Assembly or `.nupkg` files, or package identifiers with `--packages`. One required. |
| `-p`, `--packages`        | `false`    | Read the arguments as NuGet package identifiers instead of files.                   |
| `-o`, `--output`          | `docs/api` | Output directory, or a file name ending with `.zip`.                                |
| `--product`               |            | Product name written on every page. Default comes from a single NuGet package.      |
| `--product-version`       |            | Product version written next to its name.                                           |
| `--url`                   |            | Url the pages are published under.                                                  |
| `--link-extension`        |            | Extension appended to a link between pages, with or without the leading dot.        |
| `--external-doc`          |            | Link to external API documentation, written as `<namespace>=<url>`. Repeatable.     |
| `--feed`                  | nuget.org  | Address of the NuGet service index the packages come from.                          |
| `--feed-user`             |            | User name sent to the feed next to the token.                                       |
| `--feed-token`            |            | Token sent to the feed, used as the password of a basic header.                     |
| `--title-header`          | `false`    | Start every type page with a h1 title header.                                       |
| `--visibility`            | `Protected`| Lowest access modifier a member needs to be documented.                             |
| `--include-hidden`        | `false`    | Document types and members marked with `EditorBrowsableState.Never`.                |
| `--include-obsolete`      | `false`    | Document types and members marked with `Obsolete`.                                  |
| `--include-types`         |            | The only types and namespaces documented, separated by a comma or a semicolon.      |
| `--exclude-types`         |            | Types and namespaces left out, written the same way, applied after the ones above.  |
| `--quiet`                 | `false`    | Write no progress messages. Errors are written anyway.                              |

## Packages

`--packages` reads the arguments as package identifiers and downloads them:

```
docbites TagBites.IO --packages -o docs/api
```

A version comes after `@`. Without it the latest stable one is used:

```
docbites TagBites.IO@1.3.13 Newtonsoft.Json --packages -o docs/api
```

>The archive is read in place and removed afterwards, nothing is unpacked to disk.

`--feed` points at the service index of another NuGet V3 feed, `--feed-token` and `--feed-user` carry the credentials as a basic authorization header:

```
docbites MyCompany.Core --packages --feed https://nuget.tagbites.com/nuget/v3/index.json --feed-token %NUGET_TOKEN%
```

> A `.nupkg` file works as an input on its own.  
> The name and the version of the product come from the file name. 
> The file is read in place and stays where it is.

## Input patterns and target frameworks

A source may be a path or a pattern. `*` matches inside one segment, `**` crosses directories.

```
docbites "**/bin/Release/**/MyProduct*.dll" -o docs/api
```

A member present in every target says nothing about frameworks, and a member missing from some of them carries the list:

```markdown
### <a id="newtonsoft-json-jsonconvert-serializeobject(system-object)"></a> SerializeObject(object)

Serializes the specified object to a JSON string.

Available in: net20, net35, net40, net45, net6.0, netstandard2.0
```

## Type selection

`--exclude-types` excludes types or namespaces:

```
docbites lib/*/TagBites.IO.dll --exclude-types "TagBites.IO.Operations,TagBites.IO.FileHash"
```

```
docbites lib/*/TagBites.IO.dll --exclude-types "*Utils,*.Internal.*,*Base"
```

`--include-types` includes only provided types or namespaces (if not excluded):

```
docbites lib/*/TagBites.IO.dll --include-types "TagBites.IO.Operations"
```

```
docbites lib/*/TagBites.IO.dll --include-types "TagBites.IO.Operations" --exclude-types "*Internal*"
```

> Entries separated by a comma or a semicolon. Supports `*`.

## Links and anchors

Without `--url` every link between pages is relative, so the whole directory can be moved or served under any path:

```markdown
[FileHash](tagbites.io.filehash "TagBites.IO.FileHash")
```

With `--url` the same link becomes absolute. The address is used as given:

```
docbites lib/net10.0/TagBites.IO.dll --url https://tagbites.com/io/api
```

```markdown
[FileHash](https://tagbites.com/io/api/tagbites.io.filehash "TagBites.IO.FileHash")
```

A type outside the documented assemblies links to `learn.microsoft.com` when its namespace starts with `System` or `Microsoft`.

`--external-doc` adds a link to external documentation:

```
docbites lib/*/TagBites.IO.Zip.dll --external-doc "TagBites=https://tagbites.com/api/" --external-doc "MyNamespace=https://my-assembly.dev/api/"
```

```markdown
[FileSystem](https://tagbites.com/api/tagbites.io.filesystem "TagBites.IO.FileSystem")
```

> A type with no external documentation keeps its name without a link.

## Documentation comments

The generator reads `summary`, `remarks`, `example`, `returns`, `value`, `param`, `typeparam` and `exception`.  
Inline markup is converted to Markdown:  
- `see cref` and `seealso` become links, 
- `paramref` and `see langword` become code spans, 
- `list` becomes a Markdown list, 
- `code` becomes a fenced block, 
- `see href` becomes a link.  

A tag the generator does not know loses its markup and keeps its text.  

`inheritdoc` is resolved both ways: with a `cref` the named member is the source, without one the base type or the implemented interface is.

## Hidden, obsolete and private members

A type or member marked with `EditorBrowsableState.Never` is left out by default. `--include-hidden` brings it back with a **Hidden** badge. `EditorBrowsableState.Advanced` never removes anything and always adds an **Advanced** badge.

A member marked with `Obsolete` is left out the same way, and `--include-obsolete` brings it back with the reason from the attribute.

`--visibility` sets how far down the members go. `Protected` is default, use `Public`, `Internal` or `Private` if needed.

## Archive output

An output name ending with `.zip` writes the same pages into an archive:

```
docbites lib/*/TagBites.IO.dll -o TagBites.IO-docs.zip
```

