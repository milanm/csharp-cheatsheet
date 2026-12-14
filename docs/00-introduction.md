## Introduction

This C# cheat sheet is a quick reference for C# developers at all skill levels. It covers the core language features, modern patterns, and best practices as of 2026.

The cheat sheet organizes **fundamental concepts into more advanced topics**, making it useful for learning and reference.

C# has evolved significantly since its inception, with regular updates introducing powerful new features while maintaining backward compatibility.

This guide covers the language **through C# 15 (shipped with .NET 11 in November 2026)**. Every example that depends on a specific language or runtime version is labeled, so you can tell what works on the version you target.

### C# and .NET version map

| C# version | Ships with | Support | Headline features |
|---|---|---|---|
| C# 12 | .NET 8 (Nov 2023) | LTS, ended Nov 2026 | Primary constructors, collection expressions, alias any type, default lambda parameters |
| C# 13 | .NET 9 (Nov 2024) | STS, ended Nov 2026 | `params` collections, `System.Threading.Lock`, partial properties, `allows ref struct`, `\e` escape |
| C# 14 | .NET 10 (Nov 2025) | LTS, until Nov 2028 | Extension members, `field` keyword, null-conditional assignment, `nameof(List<>)`, first-class spans, lambda parameter modifiers, partial constructors and events, user-defined compound assignment |
| C# 15 | .NET 11 (Nov 2026) | STS, until Nov 2028 | Union types, `closed` hierarchies, extension indexers, labeled `break`/`continue`, collection expression arguments, memory-safety changes (preview) |

LTS (long-term support) releases get three years of updates and STS (standard-term support) releases get two.

The language version follows the target framework by default, so a project that targets `net11.0` uses C# 15. The memory-safety changes are the one part of C# 15 that is still a preview. To try them, set `<LangVersion>preview</LangVersion>` in your project file. Anything in this sheet marked *preview* can change in a later release.

🔖 Feel free to **bookmark this page** and refer to it whenever you need to refresh your knowledge of C# language features or modern development techniques.

