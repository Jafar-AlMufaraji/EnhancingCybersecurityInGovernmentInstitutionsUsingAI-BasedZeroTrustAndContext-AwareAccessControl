![AI-ZT-G Zero Trust Gateway — a shield protecting a government building](docs/ai-zt-g-cover.png)

# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control

**My graduation project in cybersecurity**

Should an employee who signed in on a familiar device this morning get the same access decision from a new device at midnight?

I built AI-ZT-G to explore that question in the context of government institutions. The project applies Zero Trust principles to sensitive documents by evaluating the context of each access request, even after a user has signed in.

## How a request is evaluated

The system calculates a trust score from five signals. The access policy uses that score to choose one of three outcomes.

| Signal | Question |
| --- | --- |
| Identity | Who is making the request? |
| Device | Is the device recognized? |
| Location | Where does the request originate? |
| Time | When is the request being made? |
| Behavior | How does this activity compare with previous patterns? |

| Decision | What happens |
| --- | --- |
| Allow | The request can proceed. |
| Require MFA | The user must complete an additional verification step. |
| Deny | The request is blocked. |

A key design choice was to separate anomaly detection from policy enforcement. ML.NET uses Randomized PCA to flag unusual patterns. The policy engine combines behavioral evidence with the other signals, so an unusual request can trigger further verification without automatically denying access.

## Exploring the application

Employees can sign in, complete verification when prompted, and request access to documents. Administrators can manage users and policies, review access logs, and investigate anomalous activity. The security dashboard summarizes requests, denials, and MFA activity over the previous 24 hours.

## Run locally

This academic prototype uses C# and .NET 8, Avalonia UI, Entity Framework Core, SQLite, and ML.NET. Use a local test environment with the .NET 8 SDK installed.

1. Clone this repository and open a terminal in its root directory.
2. On Windows, run `.\run.ps1` in PowerShell. On Linux or macOS, run `bash run.sh`.
3. Choose a sample account from the launcher's terminal output and sign in.

The launchers copy the included synthetic database and trained models into the build directory on every run. This replaces previous runtime data. To keep changes between launches, run `dotnet run --no-build --project frontend/AI-ZT-G.UI` after the initial setup.

Use the sample accounts only for local testing. Keep real credentials and sensitive documents out of this environment.

## Acknowledgments

My sincere thanks to my dear friends [Ali Safaa](https://www.linkedin.com/in/ali-safaa-897aaa281/) and [Ayman Hazim](https://www.linkedin.com/in/ayman-hazim-a8219b327/) for their support and assistance throughout my graduation project.
