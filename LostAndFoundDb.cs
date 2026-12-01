using Microsoft.Data.Sqlite;

namespace DatabasesLab;

/// <summary>
/// Saves and loads found items in a SQLite database file.
/// Every method opens its own connection and closes it before it returns.
/// </summary>
public class LostAndFoundDb
{
    private readonly string connectionString;

    /// <summary>Remembers which database file to use. Nothing is opened yet. (Given)</summary>
    public LostAndFoundDb(string path)
    {
        connectionString = "Data Source=" + path;
    }

    // ---------------------------------------------------------------
    // Part A: save it
    // ---------------------------------------------------------------

    // Opens a new connection to the database.
    private SqliteConnection Open()
    {
        SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    // Creates the items table if it does not already exist.
    public void CreateTable()
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS items (
                id          INTEGER PRIMARY KEY AUTOINCREMENT,
                description TEXT NOT NULL,
                location    TEXT NOT NULL
            )
            """;
        command.ExecuteNonQuery();
    }

    // Saves a new item and returns it with its assigned ID.
    public FoundItem Add(string description, string location)
    {
        FoundItem draft = new FoundItem(0, description, location);

        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO items (description, location)
            VALUES (@description, @location)
            RETURNING id
            """;
        command.Parameters.AddWithValue("@description", draft.Description);
        command.Parameters.AddWithValue("@location", draft.Location);

        int id = Convert.ToInt32(command.ExecuteScalar());
        return new FoundItem(id, draft.Description, draft.Location);
    }

    // TODO Exercise 1: delete the item with this id. Return true when a row was deleted.
    // Deletes an item by its ID and returns whether it was deleted.
    public bool Claim(int id)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM items WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        int rowsDeleted = command.ExecuteNonQuery();
        return rowsDeleted == 1;
    }

    // ---------------------------------------------------------------
    // Part B: read it back
    // ---------------------------------------------------------------

    // Reads each database row and turns it into a FoundItem.
    private static List<FoundItem> ReadItems(SqliteCommand command)
    {
        List<FoundItem> items = new List<FoundItem>();
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            int id = reader.GetInt32(0);
            string description = reader.GetString(1);
            string location = reader.GetString(2);
            items.Add(new FoundItem(id, description, location));
        }
        return items;
    }

    // Returns every item, oldest first.
    public List<FoundItem> All()
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, description, location FROM items
            ORDER BY id
            """;
        return ReadItems(command);
    }

    // Returns the number of items waiting to be claimed.
    public int Count()
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM items";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    // TODO Exercise 2: return items whose description or location contains the word, oldest first.

    // Returns items whose description or location contains the search word.
    public List<FoundItem> Search(string word)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, description, location FROM items
            WHERE description LIKE @pattern OR location LIKE @pattern
            ORDER BY id
            """;
        command.Parameters.AddWithValue("@pattern", "%" + word.Trim() + "%");
        return ReadItems(command);
    }
}

