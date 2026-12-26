# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Drones and student groups with unique names
- Loans with batteries and propellers, returns, active loans and a permanent loan history
- Angular frontend for all of the above
- GitHub Actions workflow that builds and tests backend and frontend
- `GET /health` reports whether the API and its database work
- Setting `Database:MigrateOnStartup` applies migrations at startup outside Development
- Docker Compose setup for the whole system
- Search and status filter for the drone list
- Optional pagination for loan lists in the API, used by the loan history page
- Read and update a single drone in the API
- Delete drones that were never loaned in the API
- Edit and delete buttons on the drones and student groups pages
- Read and rename a single student group in the API
- Delete student groups that never had a loan in the API
- Login with a shared password. The API needs the setting `Auth:Password` and does not start without it
- README, changelog and pull request template
- MIT license
