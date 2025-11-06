
### Sharing & Collaboration
- **Share a list** with other users
- Roles: **Viewer** (read-only), **Editor** (edit tasks), **Owner** (full control)
- Owner can **add/remove shares** and **change roles**

### Comments & Tags
- **Comments** on tasks (view / add / edit / delete)
- **Tags** for tasks
- View tags on a task
- View all tags
- Open a tag to see its tasks
- Add / remove a tag on a task

### Assigned Work & Search
- **Assigned to me** page with filters and sorting
- Filter by completion, due range, assignee
- Sort by due date, title, or created time
- Paging for large sets
- **Inline status toggle** (implemented via full **PUT** for reliability)
- **Search**:
- Search tasks by **title text**
- Search by **tag**
- Search **assigned tasks** with the same filters/sorts
- Overdue logic applied on results pages too

---

## 🧠 How it’s built (Design & Key Decisions)

### Architecture at a glance
- **Separation of concerns**: API owns data, auth, and business rules; MVC is a thin UI that calls the API.
- **DTOs over entities**: Controllers expose DTOs, not EF entities.
- **UTC everywhere**: database and UI use UTC to avoid timezone bugs.
- **String enums**: JSON uses `JsonStringEnumConverter` for readability and to avoid numeric drift.

### Why two projects?
- Encourages **clean boundaries** (client <-> server)
- Makes it easy to swap the UI (e.g., SPA later) or add mobile clients
- Enables independent deployment and scaling

### Reliability choices
- **Full PUT** for task updates: avoids partial-update edge cases with `PATCH /status`.  
- **Consistent overdue logic**: single rule reused across UI and API ensures the same behavior everywhere.
- **Strict routes** for sharing: `/api/todolists/{listId}/shares/{shareId}` to keep ownership checks simple and auditable.

### Security notes
- **ASP.NET Identity** for membership management
- **JWT** for API calls from MVC
- Room for **role-based authorization** on endpoints (Owner/Editor checks already applied on sharing endpoints)
- All public endpoints grouped under Swagger with auth support

---

## 🧩 Tech Stack

- **.NET 6** / ASP.NET Core (MVC + Web API)
- **Entity Framework Core** (SQL Server)
- **ASP.NET Identity** + **JWT**
- **Razor** views, **HttpClient** services
- **Swagger** for API docs

---

## 📁 Project Structure

