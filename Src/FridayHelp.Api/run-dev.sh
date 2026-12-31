#!/usr/bin/env bash
# Local dev run — secrets come from environment variables only.
export ConnectionStrings__Default="Server=(localdb)\\MSSQLLocalDB;Database=FridayHelp;Trusted_Connection=True;TrustServerCertificate=True"
export Jwt__Key="dev-only-key-change-me-32-chars-minimum-0001"
export Jwt__Issuer="FridayHelp"
export Jwt__Audience="FridayHelpClient"
export ASPNETCORE_URLS="http://localhost:5080"
dotnet run --no-build
