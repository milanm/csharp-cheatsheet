// Search titles and descriptions for every page, keyed by page slug ("" is the home page).
// The page heading (h1) and the sidebar label stay short; these texts only go into
// <title>, the meta description and the social cards. They live here and not in docs/,
// because frontmatter in docs/ would end up in the README.
//
// Keep titles under about 60 characters and descriptions between 140 and 160.
// The build fails when a page has no entry, so a new page can't ship without one.

export const site = {
  name: "C# Cheat Sheet",
  url: "https://csharpcheatsheet.dev/",
  author: {
    name: "Milan Milanović",
    url: "https://milan.milanovic.org",
    sameAs: [
      "https://github.com/milanm",
      "https://www.linkedin.com/in/milanmilanovic/",
      "https://x.com/milan_milanovic",
      "https://bsky.app/profile/milanmilanovic.bsky.social",
      "https://newsletter.techworld-with-milan.com/",
    ],
  },
};

export const seo = {
  "": {
    title: "C# Cheat Sheet: C# 15 and .NET 11 Quick Reference + PDF",
    description:
      "Modern C# cheat sheet through C# 15 and .NET 11: syntax, LINQ, async and await, pattern matching and records. Version-labeled examples and a free one-page PDF.",
  },
  "program-structure": {
    title: "C# Program Structure: Top-Level Statements, Main, dotnet",
    description:
      "How a C# program starts: dotnet new and dotnet run, top-level statements, the Main method, the .csproj file with implicit usings, and console input and output.",
  },
  comments: {
    title: "C# Comments Cheat Sheet: XML Documentation Comments",
    description:
      "C# comment syntax at a glance: single-line, multi-line and XML documentation comments, with <summary>, <param> and <returns> examples for your methods.",
  },
  strings: {
    title: "C# Strings Cheat Sheet: Interpolation and Raw Literals",
    description:
      "C# string examples: interpolation, verbatim and raw string literals (C# 11+), UTF-8 literals, the \\e escape (C# 13), common string methods and StringBuilder.",
  },
  "string-formatting": {
    title: "C# String Format Cheat Sheet: Numbers, Dates, Culture",
    description:
      "C# string formatting with real outputs: N2, F2, D5, C and P, custom formats, dates with yyyy-MM-dd, alignment, and culture from en-US to de-DE, on .NET 11.",
  },
  "basic-types-and-literals": {
    title: "C# Basic Types and Literals Cheat Sheet",
    description:
      "C# built-in types and literals: int, long, double, decimal, bool, char, DateTime, nullable types, default values, const vs readonly, init and required.",
  },
  conversions: {
    title: "C# Type Conversion Cheat Sheet: Cast, Parse, Convert",
    description:
      "C# conversions with examples: implicit and explicit casts, Parse vs TryParse with culture, the Convert class, Math.Round and banker's rounding, as and is.",
  },
  operators: {
    title: "C# Operators Cheat Sheet: ?., ??, ??=, =>, ^ and ..",
    description:
      "C# operators with examples: null-conditional ?., null-coalescing ?? and ??=, null-forgiving !, lambda =>, index ^ and range .., is, as, with, checked and >>>.",
  },
  statements: {
    title: "C# Statements Cheat Sheet: if, switch, Loops, using, yield",
    description:
      "C# control flow at a glance: if/else, switch, for, foreach, while, labeled break (C# 15), lock with System.Threading.Lock, using, unsafe code and yield.",
  },
  "methods-and-functions": {
    title: "C# Methods Cheat Sheet: Parameters, Lambdas, Extensions",
    description:
      "C# methods: expression-bodied members, ref, out, in and params, local functions, extension methods and C# 14 extension members, lambdas and overloading.",
  },
  "delegates-and-events": {
    title: "C# Delegates and Events Cheat Sheet with Examples",
    description:
      "C# delegates and events with short examples: custom delegate types, multicast delegates, += and -=, EventHandler, and raising events safely with ?.Invoke.",
  },
  "data-types": {
    title: "C# Data Types: Classes, Structs, Records, Enums, Tuples",
    description:
      "C# data types side by side: classes and structs, records and record structs, interfaces, enums, tuples and nullable types, with version labels up to C# 15.",
  },
  equality: {
    title: "C# Equality: == vs Equals, IEquatable, Records",
    description:
      "How C# compares values: == and Equals for classes, structs, records and strings, IEquatable<T> with GetHashCode, SequenceEqual, and choosing class or record.",
  },
  generics: {
    title: "C# Generics Cheat Sheet: Constraints and Generic Math",
    description:
      "C# generics with examples: generic classes and methods, where constraints (class, struct, new(), notnull, unmanaged), static abstract members and generic math.",
  },
  "classes-and-inheritance": {
    title: "C# Classes and Inheritance Cheat Sheet",
    description:
      "C# classes and inheritance: constructors, primary constructors (C# 12), abstract and sealed classes, virtual and override, polymorphism, operator overloading.",
  },
  collections: {
    title: "C# Collections Cheat Sheet: List, Dictionary, HashSet",
    description:
      "C# collections at a glance: collection expressions (C# 12), arrays, spans, indices and ranges, List, Dictionary, HashSet, Queue and Stack, with short examples.",
  },
  linq: {
    title: "C# LINQ Cheat Sheet: Where, Select, GroupBy, Join",
    description:
      "C# LINQ examples: Where, Select, OrderBy, GroupBy, Join and aggregation, plus the newer operators from .NET 6 to .NET 11 such as CountBy, LeftJoin and Shuffle.",
  },
  "pattern-matching": {
    title: "C# Pattern Matching Cheat Sheet: switch, List Patterns",
    description:
      "C# pattern matching examples: type, property, tuple, logical and list patterns, discards, switch expressions, plus C# 15 union types and closed hierarchies.",
  },
  exceptions: {
    title: "C# Exceptions Cheat Sheet: try/catch, throw, Filters",
    description:
      "C# exception handling: try-catch-finally, exception filters with when, throw vs throw ex, custom exceptions, and performance tips for when to use each one.",
  },
  "disposing-resources": {
    title: "C# IDisposable and using: Dispose, await using, Patterns",
    description:
      "Releasing resources in C#: using statements and declarations, await using with IAsyncDisposable, writing a disposable class, and the dispose pattern.",
  },
  "asynchronous-programming": {
    title: "C# Async/Await Cheat Sheet: Task, ValueTask, Cancellation",
    description:
      "C# async and await at a glance: Task and Task<T>, async guidelines, exception handling, CancellationToken, Task.WhenAll, ValueTask and async streams.",
  },
  "code-organization": {
    title: "C# Code Organization: Namespaces, Access Modifiers",
    description:
      "C# code organization: file-scoped namespaces, global using, file-local types, partial classes, access modifiers, the field keyword (C# 14) and file-based apps.",
  },
  "csharp-versions": {
    title: "C# Version History: Main Features from C# 6 to C# 15",
    description:
      "Every important C# feature from C# 6 to C# 15, with before and after code tested on each version. Pick your C# version and see the features you are missing.",
  },
  "whats-new-in-c-14-and-c-15": {
    title: "What's New in C# 14 and C# 15: Feature Cheat Sheet",
    description:
      "Every new feature in C# 14 (.NET 10) and C# 15 (.NET 11) in two tables: extension members, the field keyword, union types and closed hierarchies, with examples.",
  },
  "common-mistakes": {
    title: "Common C# Mistakes and How to Fix Them",
    description:
      "12 common C# mistakes, each with the wrong code, the real output and the fix: throw ex, First vs Single, Any(), IQueryable, Task.WhenAll, const, DateTime.Now.",
  },
  "editorconfig-for-modern-csharp": {
    title: "Enforce Modern C# with .editorconfig and dotnet build",
    description:
      "A tested .editorconfig that fails dotnet build on old C# forms, from file-scoped namespaces to collection expressions, and only asks for what your C# has.",
  },
  typescript: {
    title: "C# for TypeScript Developers: Side-by-Side Cheat Sheet",
    description:
      "Learn C# from TypeScript: the main differences and a quick map from TS to C#, from Promise to Task, map and filter to LINQ, and npm to NuGet, side by side.",
  },
  "typescript/types-and-variables": {
    title: "TypeScript vs C#: Types, Variables, Interfaces, Records",
    description:
      "TypeScript and C# side by side: let and const vs var, number vs int, double and decimal, template strings, interfaces vs records, any and unknown, and enums.",
  },
  "typescript/null-and-undefined": {
    title: "TypeScript vs C#: null, undefined and Nullable Types",
    description:
      "How C# handles null, for TypeScript developers: nullable reference types, ?. and ??, no truthiness, optional properties and parameters, and default values.",
  },
  "typescript/classes-and-interfaces": {
    title: "TypeScript vs C#: Classes, Interfaces, Access Modifiers",
    description:
      "Classes in TypeScript and C# side by side: constructors and primary constructors, properties vs fields, private by default, named interfaces, abstract classes.",
  },
  "typescript/generics": {
    title: "TypeScript vs C#: Generics, Constraints, No keyof",
    description:
      "Generics in TypeScript and C#: generic functions and classes, extends vs where constraints, no keyof or mapped types and what to use instead, run-time generics.",
  },
  "typescript/unions-and-narrowing": {
    title: "TypeScript vs C#: Union Types and Narrowing (C# 15)",
    description:
      "TypeScript discriminated unions in C#: C# 15 union types, closed hierarchies, exhaustive switch, narrowing with patterns, string literal types and Result types.",
  },
  "typescript/errors": {
    title: "TypeScript vs C#: Errors, try/catch and Exceptions",
    description:
      "Error handling in TypeScript and C# side by side: throw, typed catch instead of unknown, exception filters with when, custom exceptions, async errors, using.",
  },
  "typescript/async-and-await": {
    title: "TypeScript vs C#: Promise vs Task, async and await",
    description:
      "Async in TypeScript and C# side by side: Promise vs Task, Promise.all vs Task.WhenAll, AbortController vs CancellationToken, for await vs await foreach.",
  },
  "typescript/arrays-and-linq": {
    title: "TypeScript vs C#: Array Methods vs LINQ (map, filter)",
    description:
      "TypeScript array methods mapped to C# LINQ: map, filter and reduce vs Select, Where and Aggregate, grouping, Map and Set vs Dictionary and HashSet, spread.",
  },
  "typescript/modules-and-packages": {
    title: "TypeScript vs C#: Modules, npm vs NuGet, tsconfig",
    description:
      "For TypeScript developers: imports vs namespaces, npm and package.json vs NuGet and .csproj, tsconfig vs project settings, and one-file scripts with dotnet run.",
  },
};

// C# pages and the TypeScript page on the same topic link to each other.
export const typescriptPairs = {
  "pattern-matching": "typescript/unions-and-narrowing",
  "asynchronous-programming": "typescript/async-and-await",
  collections: "typescript/arrays-and-linq",
  linq: "typescript/arrays-and-linq",
  "data-types": "typescript/types-and-variables",
  "basic-types-and-literals": "typescript/types-and-variables",
  "code-organization": "typescript/modules-and-packages",
  "classes-and-inheritance": "typescript/classes-and-interfaces",
  generics: "typescript/generics",
  exceptions: "typescript/errors",
};
