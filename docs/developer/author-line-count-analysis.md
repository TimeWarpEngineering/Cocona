# Cocona Repository Author Line Count Analysis

*Analysis Date: 2025-07-22*

## Overview

This document provides a comprehensive analysis of code contributions to the Cocona repository by author, based on git blame statistics.

## Repository Statistics

- **Total files**: 430
- **Total C# files**: 331
- **Total lines in C# files**: 26,908

## Author Contributions

### C# Source Files (.cs)

| Author           |  Lines | Percentage | Total Commits |
| ---------------- | -----: | ---------- | ------------- |
| Mayuki Sawatari  | 22,796 | 83.9%      | 436           |
| Steven T. Cramer |  4,132 | 15.2%      | 44            |
| Eugene Krapivin  |     76 | 0.3%       | 2             |
| Gleb             |     62 | 0.2%       | 1             |
| Anotsu           |     56 | 0.2%       | 1             |
| Dominik.Kotecki  |     28 | 0.1%       | 3             |
| Hugo Woodiwiss   |      4 | <0.1%      | 3             |
| Wayne Yao        |      2 | <0.1%      | 5             |
| David Langr      |      2 | <0.1%      | 1             |
| faviann          |      1 | <0.1%      | 2             |
| Patrick Forrer   |      1 | <0.1%      | 1             |
| Moreal           |      1 | <0.1%      | 3             |

### All Text Files

Including .cs, .csproj, .props, .md, .json, .yml, .yaml, .xml, and .txt files:

| Author                   |  Lines | Percentage |
| ------------------------ | -----: | ---------- |
| Mayuki Sawatari          | 24,691 | 78.9%      |
| Steven T. Cramer         |  6,238 | 19.9%      |
| Dominik.Kotecki          |    104 | 0.3%       |
| Eugene Krapivin          |     91 | 0.3%       |
| Gleb                     |     62 | 0.2%       |
| Anotsu                   |     56 | 0.2%       |
| Others (13 contributors) |     33 | 0.1%       |

### All Contributors

Complete list of contributors by commit count:

| Author           | Commits |
| ---------------- | ------: |
| Mayuki Sawatari  |     436 |
| Steven T. Cramer |      44 |
| Wayne Yao        |       5 |
| Dominik.Kotecki  |       3 |
| Hugo Woodiwiss   |       3 |
| Moreal           |       3 |
| Eugene Krapivin  |       2 |
| faviann          |       2 |
| Anotsu           |       1 |
| Benjamin Evenson |       1 |
| David Langr      |       1 |
| Dániel Tar       |       1 |
| Eugene Rebedailo |       1 |
| Felix Kröner     |       1 |
| François Lajoie  |       1 |
| Gleb             |       1 |
| Hong Minhee      |       1 |
| Ignacio Calvo    |       1 |
| MysticBoy        |       1 |
| Patrick Forrer   |       1 |
| Vikram Ramanthan |       1 |
| hanachiru        |       1 |

## Recent Development Activity

### Last 30 Commits
All 30 most recent commits were made by **Steven T. Cramer**, indicating active current development on the project.

## Key Insights

1. **Primary Author**: Mayuki Sawatari is the original creator and primary author of Cocona, having contributed approximately 84% of the C# codebase and made 436 commits.

2. **Active Development**: Steven T. Cramer has become the primary active contributor, responsible for all recent commits and contributing approximately 15% of the C# codebase.

3. **Community Contributions**: The project has received contributions from 22 different authors, demonstrating community interest and adoption.

4. **Code Distribution**: The vast majority of the codebase (>99%) has been written by the top two contributors, with smaller contributions from the community primarily consisting of bug fixes and minor enhancements.

5. **Project Maturity**: With 331 C# files and nearly 27,000 lines of code, Cocona represents a substantial and mature framework for building CLI applications in .NET.

## Analysis Method

This analysis was generated using git blame statistics to determine the current author of each line of code in the repository. The statistics represent the current state of the codebase and may not fully reflect the historical contribution patterns if significant refactoring has occurred.

### Commands Used

```bash
# Commit count by author
git shortlog -sn --all

# Line count for C# files
git ls-tree -r HEAD --name-only | grep '\.cs$' | xargs -I {} git blame --line-porcelain {} 2>/dev/null | grep "^author " | sed 's/author //' | sort | uniq -c | sort -nr

# Line count for all text files
git ls-tree -r HEAD --name-only | grep -E '\.(cs|csproj|props|md|json|yml|yaml|xml|txt)$' | xargs -I {} git blame --line-porcelain {} 2>/dev/null | grep "^author " | sed 's/author //' | sort | uniq -c | sort -nr

# Recent commits
git log --pretty=format:"%an" -30 | sort | uniq -c | sort -nr
```