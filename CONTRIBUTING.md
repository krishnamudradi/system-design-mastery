# Contributing to system-design-mastery-60d

Thank you for your interest in contributing! This repo is primarily a personal preparation journal, but community improvements are welcome.

## What to Contribute

### Design Solutions
- Add or improve designs under `designs/` using the RANCS template
- Ensure all 5 RANCS sections are complete
- Include ASCII architecture diagrams
- Add data model SQL schemas
- Specify trade-offs explicitly

### Build Projects
- Add implementations under `src/`
- Follow existing project structure (.csproj + Program.cs pattern)
- Include working test harness in `Main`
- Add header comment explaining the system design concept

### Theory Files
- Improvements to existing day-*.md files
- Add Real-World Examples from your experience
- Correct factual errors with sources

### Estimation Drills
- Add new drills under `estimation-drills/`
- Follow existing file format
- Include self-grade criteria

## Code Style

- C# 12 / .NET 8
- Enable `Nullable` and `ImplicitUsings`
- XML doc comments on public interfaces
- No external NuGet dependencies (keep builds self-contained)
- Prefer clarity over cleverness — this is educational code

## Commit Conventions

Follow [Conventional Commits](https://www.conventionalcommits.org/):

```
feat(designs): add web crawler RANCS solution
fix(src): correct LRU eviction order bug
docs(theory): update Day 14 consistent hashing examples
chore: update .gitignore for Rider IDE
```

## Pull Request Process

1. Fork the repository
2. Create a branch: `git checkout -b feat/your-improvement`
3. Make your changes
4. Ensure all .NET projects build: `dotnet build src/SystemDesignMastery.sln`
5. Open a PR with a clear description of what and why

## Issue Templates

Use the provided GitHub Issue templates:
- **Design Problem**: for new or improved design solutions
- **Build Project**: for new or improved .NET implementations

## Code of Conduct

Be kind, be precise, cite your sources, and don't submit AI-generated walls of text without editorial judgment.
