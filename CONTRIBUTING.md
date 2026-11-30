# Contributing

You can help AuroraMic with a bug report, a feature request, a code change, or
a documentation change.

## Report a bug

1. Use the bug report form in GitHub Issues.
2. Give the AuroraMic version, the operating system, and the phone model.
3. Give the steps that cause the problem.
4. Add a log or a screenshot when possible.

Do not include secrets, recordings, or personal data.

## Change the code

1. Fork the repository.
2. Make a branch with a short name.
3. Build the solution and run the tests.
4. Add a test for each behavior change.
5. Update `CHANGELOG.md` for a user-visible change.
6. Open a pull request. Describe the problem and the change.

```bash
dotnet build AuroraMic.slnx -c Release
dotnet test AuroraMic.Tests/AuroraMic.Tests.fsproj -c Release
```

The project uses these rules:

- The build must have no warning. The project sets
  `TreatWarningsAsErrors`.
- Keep each change small and focused.
- Use the same style as the adjacent code.
- Write documentation in ASD-STE100 Simplified Technical English. See
  [docs/STYLE.md](docs/STYLE.md).
- Write the commit message in the imperative. Example: "Add manual IP field".

## Documentation

Documentation changes are also welcome. Run these checks before you send a
change:

1. Read each sentence alone.
2. Make sure that each instruction has a maximum of 20 words.
3. Use the active voice.
4. Use the same term for the same item.

## License

When you send a contribution, you agree that AuroraMic can publish it under the
MIT License.
