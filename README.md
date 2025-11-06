# ToDoListApp — ASP.NET Core MVC + Web API + EF Core + Identity (.NET 6)

Production-style **To-Do platform** built as two apps with a clean client–server split:

- `TodoListApp.WebApi` — ASP.NET Core **Web API** (EF Core + SQL Server, ASP.NET **Identity + JWT**)
- `TodoListApp.WebApp` — ASP.NET Core **MVC** (Razor UI) that talks to the API via **HttpClient**

Focus: reliability (full-PUT updates), **UTC everywhere**, “**Assigned to me**” workflow, **list sharing** (Viewer/Editor/Owner), **tags**, **comments**, and **search**. Enums are serialized as **strings**.

---

## 🔎 Quick Overview

- Create accounts, sign in/out, reset password  
- Create **lists**, add **tasks** in lists  
- Assign tasks to users; **overdue** highlighting  
- **Share** lists with roles (Viewer / Editor / Owner)  
- Add **tags** and **comments** to tasks  
- **Search** tasks (title), search **assigned** tasks with filters/sorting  
- MVC ↔ API auth via **JWT** bearer tokens

---

## 📌 Table of Contents
1. [Feature Set](#feature-set)
2. [Architecture](#architecture)
3. [Data Model](#data-model)
4. [API Contracts](#api-contracts)
5. [Project Structure](#project-structure)
6. [Local Setup](#local-setup)
7. [Using the App (Step by Step)](#using-the-app-step-by-step)
8. [Quality & Conventions](#quality--conventions)
9. [Diagnostics & Logging](#diagnostics--logging)
10. [Security Notes](#security-notes)
11. [Performance Notes](#performance-notes)
12. [Accessibility & i18n](#accessibility--i18n)
13. [Deployment](#deployment)
14. [CI/CD (GitHub Actions)](#cicd-github-actions)
15. [Backlog Status](#backlog-status)
16. [Roadmap](#roadmap)
17. [FAQ](#faq)
18. [License](#license)

---

## Feature Set

### Accounts & Security
- **Sign up / Sign in / Sign out**
- **Password reset** (forgot password email flow)
- **JWT** bearer tokens used by MVC when calling API
- Role/claim ready (Owner/Editor enforced for shares)

### Lists & Tasks
- CRUD for **To-Do Lists**
- CRUD for **Tasks** inside lists
- **Task details** page
- **Due dates** + **Overdue** highlighting (single rule used everywhere):

## Screnshoots:
  <img width="1895" height="913" alt="image" src="https://github.com/user-attachments/assets/a3a7f718-1a8e-4d10-9433-547e30a83843" />
  <img width="1902" height="781" alt="image" src="https://github.com/user-attachments/assets/bd07f377-f295-4e31-930b-f408a95d62d1" />
  <img width="1901" height="912" alt="image" src="https://github.com/user-attachments/assets/8e2659c6-5509-4416-9b68-788d0d86f447" />


