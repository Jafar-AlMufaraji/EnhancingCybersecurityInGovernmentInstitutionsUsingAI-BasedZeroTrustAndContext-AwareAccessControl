![Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control — a shield protecting a government building](docs/cover.png)

# Enhancing Cybersecurity in Government Institutions Using AI-Based Zero Trust and context-aware access control

**My graduation project in cybersecurity**

Should an employee who signed in on a familiar device this morning get the same access decision from a new device at midnight?

I built this desktop application to explore that question in the context of government institutions. The project applies Zero Trust principles to sensitive documents by evaluating the context of each access request, even after a user has signed in.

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

> [!IMPORTANT]
> **Running this project from source requires the [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0).** The runtime alone cannot build the project.
> After installation, open a new terminal and run `dotnet --list-sdks`. Look for an entry starting with `8.0.`.

Extract the repository ZIP into a short path such as `C:\Gateway`, or clone the repository there. Open a terminal in the folder containing `run.ps1` and `run.sh`. The first build needs internet access to restore NuGet packages. SQLite is included, so there is no separate database server to configure.

| Platform | First launch |
| --- | --- |
| Windows PowerShell | `.\run.ps1` |
| Linux or macOS | `bash run.sh` |

**The launch scripts reset the working database and models on every run.** To reopen the application and keep local changes after the first setup, run the following command from the repository root.

```sh
dotnet run --no-build --project frontend/Gateway.UI
```

## Test accounts

These credentials belong to the synthetic database included with this academic prototype. Use them only in a local test environment. Never use real credentials or confidential documents.

| Role | Username | Password |
| --- | --- | --- |
| Administrator | `noor.albasri.3` | `Seed@Emp3` |
| Manager | `noor.albaghdadi.1` | `Seed@Emp1` |
| Employee | `maryam.albaghdadi.4` | `Seed@Emp4` |

## Try the access workflow

1. Enter the employee username and password exactly as shown above and select **Sign in**.
2. If the app requests MFA, enter the six-digit code shown on the verification screen and select **Verify**. This on-screen code is a simulation for local testing.
3. If access is granted, open the documents view and request a sample document. A valid password alone does not guarantee access. The policy also evaluates the request context.
4. Sign out and try the manager account to compare the available actions.
5. Sign in as the administrator and open **Security Dashboard**. Review the recent requests, MFA rate, and denials. Open **Access Logs** to inspect individual decisions and compare them with the policy settings.

If a request is denied, review the recorded decision before retrying. If you changed a test password and need the original accounts, close the application and run the first-launch script again only if you are ready to discard local changes.

## Acknowledgments

My sincere thanks to my dear friends [Ali Safaa](https://www.linkedin.com/in/ali-safaa-897aaa281/) and [Ayman Hazim](https://www.linkedin.com/in/ayman-hazim-a8219b327/) for their support and assistance throughout my graduation project.
