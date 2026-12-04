# MotoRent

MotoRent is a motorcycle rental web application. Owners can publish motorcycle listings, and renters can browse available motorcycles and request a rental for selected dates.

## Features

- Search and filter listings, with live search suggestions.
- Create and edit listings with a motorcycle category, city, daily price, photo gallery, and cover photo.
- Save listings to favorites.
- Check availability and select rental dates using an interactive React calendar.
- Submit and track rental requests. Owners can accept or decline requests for their listings.
- Register, sign in, and edit profile details. Users must be at least 18 years old to publish a listing.
- Manage users and roles, restrict publishing, and moderate listing photos through the administration area.

## Tech Stack

| Component | Technologies |
| --- | --- |
| Web application | C#, .NET 8, ASP.NET Core MVC, MVC Areas |
| User interface | Razor views, sections and partial views, Bootstrap |
| Rental calendar | React, JavaScript |
| Database | Microsoft SQL Server, Entity Framework Core |
| Authentication and roles | ASP.NET Core Identity |
| Automated tests | xUnit |

## Getting Started

### Prerequisites

- .NET 8 SDK
- Visual Studio 2022
- SQL Server LocalDB on Windows, or another SQL Server instance

### Local Setup

1. Clone the repository and open `MotoRent.sln` in Visual Studio.
2. If you use a SQL Server instance other than the default LocalDB instance, set `ConnectionStrings:DefaultConnection` in the `MotoRent.Web` project’s User Secrets.
3. Open **Package Manager Console**, select `MotoRent.Web` as the **Default project**, and apply the database migrations.

   ```powershell
   Update-Database
   ```

4. Set `MotoRent.Web` as the startup project and press **F5**.

MotoRent creates the `User`, `Administrator`, and `Moderator` roles at startup if they are missing. To access the administration dashboard, assign the `Administrator` role to a registered test account.

## Demo Walkthrough

1. Sign in with an owner account and publish a motorcycle listing.
2. Sign in with a second account, open the listing, select available dates, and submit a rental request.
3. Return to the owner account and accept the request.
4. Sign in with the renter account again and verify the status on the **Моите заявки** page.

## Project Structure

- `MotoRent.Web` contains the MVC application, views, models, services, and database migrations.
- `MotoRent.Tests` contains automated tests, including tests for rental request date validation.

## Running Tests

From the repository root, run:

```bash
dotnet test MotoRent.sln
```