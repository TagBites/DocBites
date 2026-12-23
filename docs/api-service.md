# API Service

The free API service builds the documentation of any NuGet package and returns it as a `.zip` file, which a workflow can download without installing the tool.

```
GET https://tagbites.com/docbites/api/v1/{packageId}?{parameters}
```

```
curl -o docs.zip "https://tagbites.com/docbites/api/v1/TagBites.IO?version=1.3.13"
```

> The service reads only from `nuget.org`.  
> Without the `version` parameter the latest stable version is used.

## Parameters

Every option of the command is a query parameter, apart from the feed and the output. A parameter value is required.

| Parameter          | Default     | Meaning                                                                            |
| ------------------ | ----------- | ---------------------------------------------------------------------------------- |
| `version`          | latest      | Package version. The latest stable one when it is missing.                         |
| `product`          |             | Product name written on every page. Default comes from a single NuGet package.     |
| `product-version`  |             | Product version written next to its name.                                          |
| `url`              |             | Url the pages are published under.                                                 |
| `link-extension`   |             | Extension appended to a link between pages, with or without the leading dot.       |
| `external-doc`     |             | Link to external API documentation, written as `<namespace>=<url>`. Repeatable.    |
| `title-header`     | `false`     | Start every type page with a h1 title header.                                      |
| `visibility`       | `Protected` | Lowest access modifier a member needs to be documented.                            |
| `include-hidden`   | `false`     | Document types and members marked with `EditorBrowsableState.Never`.               |
| `include-obsolete` | `false`     | Document types and members marked with `Obsolete`.                                 |
| `include-types`    |             | The only types and namespaces documented, separated by a comma or a semicolon.     |
| `exclude-types`    |             | Types and namespaces left out, written the same way, applied after the ones above. |

Example:

```
curl -o docs.zip "https://tagbites.com/docbites/api/v1/TagBites.IO?visibility=Public&exclude-types=*Internal*,*Utils&link-extension=md&include-hidden=true"
```

## Limits

| Limit                                  | Value         | Resets       |
| -------------------------------------- | ------------- | ------------ |
| Requests from one IP address           | 20 per minute | every minute |
| Running time of the service, all users | 3 hours a day | midnight UTC |

A request over a limit returns `429` with a `Retry-After` header. A result served from the cache does not count towards either limit.

> The result for a given `version` stays in the cache for up to 30 days.  
> The [command line tool](https://www.nuget.org/packages/DocBites/) has no limits.

## Terms

The service is free and provided as is, without warranty or guaranteed availability.

The generated documentation comes from the package, and its content belongs to the package authors. Check the package license before publishing it.

DocBites is not affiliated with NuGet or Microsoft. Send a problem report or a request to remove content to [contact@tagbites.com](mailto:contact@tagbites.com).

The [Terms of Use](https://tagbites.com/terms-of-use/) and the [Privacy Policy](https://tagbites.com/privacy/) apply.
