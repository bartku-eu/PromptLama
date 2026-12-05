param([string]$Configuration = "Release")
dotnet build PromptLama.sln -c $Configuration
