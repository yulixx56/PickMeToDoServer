
using MySql.Data.MySqlClient;

var builder = WebApplication.CreateBuilder(args);

// Ïîëó÷àåì ñòðîêó ïîäêëþ÷åíèÿ èç appsettings.json
string connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")!;

// Ñîçäà¸ì ïðèëîæåíèå
var app = builder.Build();


// ==================================================
// 1. ÐÅÃÈÑÒÐÀÖÈß ÏÎËÜÇÎÂÀÒÅËß
// POST /api/users/register
// ==================================================

app.MapPost("/api/users/register", async (RegisterRequest request) =>
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    string sql = @"INSERT INTO user (login, password, name, role)
                   VALUES (@login, @password, @name, @role)";

    await using var cmd = new MySqlCommand(sql, conn);

    cmd.Parameters.AddWithValue("@login", request.Login);
    cmd.Parameters.AddWithValue("@password", request.Password);
    cmd.Parameters.AddWithValue("@name", request.Name);
    cmd.Parameters.AddWithValue("@role", request.Role);

    await cmd.ExecuteNonQueryAsync();

    return Results.Ok("Ïîëüçîâàòåëü çàðåãèñòðèðîâàí");
});


// ==================================================
// 2. ÀÂÒÎÐÈÇÀÖÈß
// POST /api/users/login
// ==================================================

app.MapPost("/api/users/login", async (LoginRequest request) =>
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    string sql = @"SELECT iduser, password, name, role
                   FROM user
                   WHERE login = @login";

    await using var cmd = new MySqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@login", request.Login);

    await using var reader = await cmd.ExecuteReaderAsync();

    if (!await reader.ReadAsync())
        return Results.NotFound("Ïîëüçîâàòåëü íå íàéäåí");

    string password = reader["password"].ToString()!;

    // Ïðîâåðÿåì ïàðîëü
    if (password != request.Password)
        return Results.BadRequest("Íåâåðíûé ïàðîëü");

    // Âîçâðàùàåì äàííûå ïîëüçîâàòåëÿ
    return Results.Ok(new
    {
        Id = reader["iduser"],
        Name = reader["name"],
        Role = reader["role"]
    });
});


// ==================================================
// 3. ÏÎËÓ×ÅÍÈÅ ÇÀÄÀ× ÏÎËÜÇÎÂÀÒÅËß
// GET /api/tasks/1
// ==================================================

app.MapGet("/api/tasks/{userId}", async (int userId) =>
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    string sql = @"SELECT idtask, task_name, task_text,
                          status, category
                   FROM task
                   WHERE user = @userId";

    await using var cmd = new MySqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@userId", userId);

    await using var reader = await cmd.ExecuteReaderAsync();

    var tasks = new List<object>();

    while (await reader.ReadAsync())
    {
        tasks.Add(new
        {
            Id = reader["idtask"],
            Name = reader["task_name"],
            Text = reader["task_text"],
            Status = reader["status"],
            Category = reader["category"]
        });
    }

    return Results.Ok(tasks);
});


// ==================================================
// 4. ÄÎÁÀÂËÅÍÈÅ ÇÀÄÀ×È
// POST /api/tasks
// ==================================================

app.MapPost("/api/tasks", async (CreateTaskRequest request) =>
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    string sql = @"INSERT INTO task
                   (`user`, task_name, task_text, category, status)
                   VALUES (@user, @name, @text, @category, @status)";

    await using var cmd = new MySqlCommand(sql, conn);

    cmd.Parameters.AddWithValue("@user", request.UserId);
    cmd.Parameters.AddWithValue("@name", request.Name);
    cmd.Parameters.AddWithValue("@text", request.Text);
    cmd.Parameters.AddWithValue("@category", request.Category);
    cmd.Parameters.AddWithValue("@status", request.Status);

    await cmd.ExecuteNonQueryAsync();

    return Results.Ok("Çàäà÷à äîáàâëåíà");
});


// ==================================================
// 5. ÈÇÌÅÍÅÍÈÅ ÇÀÄÀ×È
// PUT /api/tasks/1
// ==================================================

app.MapPut("/api/tasks/{id}", async (int id, UpdateTaskRequest request) =>
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    string sql = @"UPDATE task
                   SET task_name = @name,
                       task_text = @text,
                       category = @category,
                       status = @status
                   WHERE idtask = @id";

    await using var cmd = new MySqlCommand(sql, conn);

    cmd.Parameters.AddWithValue("@id", id);
    cmd.Parameters.AddWithValue("@name", request.Name);
    cmd.Parameters.AddWithValue("@text", request.Text);
    cmd.Parameters.AddWithValue("@category", request.Category);
    cmd.Parameters.AddWithValue("@status", request.Status);

    await cmd.ExecuteNonQueryAsync();

    return Results.Ok("Çàäà÷à èçìåíåíà");
});


// ==================================================
// 6. ÓÄÀËÅÍÈÅ ÇÀÄÀ×È
// DELETE /api/tasks/1
// ==================================================

app.MapDelete("/api/tasks/{id}", async (int id) =>
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    string sql = "DELETE FROM task WHERE idtask = @id";

    await using var cmd = new MySqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@id", id);

    await cmd.ExecuteNonQueryAsync();

    return Results.Ok("Çàäà÷à óäàëåíà");
});


// ==================================================
// 7. ÈÇÌÅÍÅÍÈÅ ÑÒÀÒÓÑÀ ÇÀÄÀ×È
// PATCH /api/tasks/1/complete
// ==================================================

app.MapPatch("/api/tasks/{id}/complete",
    async (int id, CompleteTaskRequest request) =>
    {
        await using var conn = new MySqlConnection(connectionString);
        await conn.OpenAsync();

        string sql = "UPDATE task SET status = @status WHERE idtask = @id";

        await using var cmd = new MySqlCommand(sql, conn);

        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@status",
            Convert.ToInt32(request.IsCompleted));

        await cmd.ExecuteNonQueryAsync();

        return Results.Ok("Ñòàòóñ èçìåí¸í");
    });


// ==================================================
// 8. ÏÎËÓ×ÅÍÈÅ ÑÏÈÑÊÀ ÊÀÒÅÃÎÐÈÉ
// GET /api/categories
// ==================================================

app.MapGet("/api/categories", async () =>
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    string sql = "SELECT idcategory, category_name FROM category";

    await using var cmd = new MySqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    var categories = new List<object>();

    while (await reader.ReadAsync())
    {
        categories.Add(new
        {
            Id = reader["idcategory"],
            Name = reader["category_name"]
        });
    }

    return Results.Ok(categories);
});


// Çàïóñê HTTP-ñåðâåðà
app.Run();


// ==================================================
// ÌÎÄÅËÈ ÇÀÏÐÎÑÎÂ
// ==================================================

record RegisterRequest(
    string Login,
    string Password,
    string Name,
    int Role = 0
);

record LoginRequest(
    string Login,
    string Password
);

record CreateTaskRequest(
    int UserId,
    string Name,
    string Text,
    int Category,
    int Status
);

record UpdateTaskRequest(
    string Name,
    string Text,
    int Category,
    int Status
);

record CompleteTaskRequest(
    bool IsCompleted
);
