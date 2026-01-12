using Microsoft.Data.Sqlite;
using System;
using System.Globalization;
using System.IO;

namespace CrudFramework.DemoWpf.Data
{
    public static class DbInit
    {
        public static void EnsureCreatedAndSeeded(string dbPath)
        {
            var newDb = !File.Exists(dbPath);
            if (newDb)
            {
                using (File.Create(dbPath)) { }
            }

            using (var con = new SqliteConnection($"Data Source={dbPath}"))
            {
                con.Open();

                CreateSchema(con);

                if (IsEmpty(con))
                {
                    Seed(con);
                }
            }
        }

        private static void CreateSchema(SqliteConnection con)
        {
            Exec(con, @"PRAGMA foreign_keys=ON;");

            Exec(con, @"
CREATE TABLE IF NOT EXISTS Customers(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  Name TEXT NOT NULL,
  Age INTEGER NOT NULL,
  IsActive INTEGER NOT NULL,
  CreatedAt TEXT NOT NULL
);");

            Exec(con, @"
CREATE TABLE IF NOT EXISTS Orders(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  CustomerId INTEGER NOT NULL,
  Number TEXT NOT NULL,
  Total REAL NOT NULL,
  CreatedAt TEXT NOT NULL,
  FOREIGN KEY(CustomerId) REFERENCES Customers(Id) ON DELETE RESTRICT
);");

            Exec(con, @"
CREATE TABLE IF NOT EXISTS Tags(
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  Name TEXT NOT NULL
);");

            Exec(con, @"
CREATE TABLE IF NOT EXISTS CustomerTags(
  CustomerId INTEGER NOT NULL,
  TagId INTEGER NOT NULL,
  PRIMARY KEY(CustomerId, TagId),
  FOREIGN KEY(CustomerId) REFERENCES Customers(Id) ON DELETE CASCADE,
  FOREIGN KEY(TagId) REFERENCES Tags(Id) ON DELETE CASCADE
);");

            Exec(con, @"CREATE INDEX IF NOT EXISTS IX_Orders_CustomerId ON Orders(CustomerId);");
            Exec(con, @"CREATE INDEX IF NOT EXISTS IX_Customers_Name ON Customers(Name);");
            Exec(con, @"CREATE INDEX IF NOT EXISTS IX_Tags_Name ON Tags(Name);");
        }

        private static bool IsEmpty(SqliteConnection con)
        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM Customers;";
                var n = Convert.ToInt64(cmd.ExecuteScalar());
                return n == 0;
            }
        }

        private static void Seed(SqliteConnection con)
        {
            var rnd = new Random(12345);
            var now = DateTime.UtcNow;

            // Tags (12)
            var tags = new[]
            {
                "VIP","New","Problem","Hot","Cold","Export","Internal","Blocked","Audit","Service","Trial","Partner"
            };

            foreach (var t in tags)
            {
                Exec(con, "INSERT INTO Tags(Name) VALUES(@n);", ("@n", t));
            }

            // Customers (25)
            for (int i = 1; i <= 25; i++)
            {
                var name = $"Customer {i:00}";
                var age = rnd.Next(18, 71);
                var active = (i % 4 != 0); // ~75% active
                var created = now.AddDays(-rnd.Next(0, 180));

                Exec(con,
                    "INSERT INTO Customers(Name,Age,IsActive,CreatedAt) VALUES(@n,@a,@ia,@c);",
                    ("@n", name),
                    ("@a", age),
                    ("@ia", active ? 1 : 0),
                    ("@c", ToIso(created)));
            }

            // Orders (120)
            for (int i = 1; i <= 120; i++)
            {
                var custId = rnd.Next(1, 26);
                var number = $"ORD-{rnd.Next(10000, 99999)}";
                var total = Math.Round(rnd.NextDouble() * 5000.0, 2);
                var created = now.AddDays(-rnd.Next(0, 120));

                Exec(con,
                    "INSERT INTO Orders(CustomerId,Number,Total,CreatedAt) VALUES(@cid,@n,@t,@c);",
                    ("@cid", custId),
                    ("@n", number),
                    ("@t", total),
                    ("@c", ToIso(created)));
            }

            // CustomerTags random (each customer 0..4 tags)
            for (int custId = 1; custId <= 25; custId++)
            {
                var count = rnd.Next(0, 5);
                for (int j = 0; j < count; j++)
                {
                    var tagId = rnd.Next(1, tags.Length + 1);
                    Exec(con,
                        "INSERT OR IGNORE INTO CustomerTags(CustomerId,TagId) VALUES(@c,@t);",
                        ("@c", custId),
                        ("@t", tagId));
                }
            }
        }

        private static void Exec(SqliteConnection con, string sql, params (string, object)[] p)
        {
            using (var cmd = con.CreateCommand())
            {
                cmd.CommandText = sql;
                foreach (var (k, v) in p)
                {
                    var par = cmd.CreateParameter();
                    par.ParameterName = k;
                    par.Value = v ?? DBNull.Value;
                    cmd.Parameters.Add(par);
                }
                cmd.ExecuteNonQuery();
            }
        }

        public static string ToIso(DateTime dtUtc)
        {
            // ensure UTC
            if (dtUtc.Kind != DateTimeKind.Utc) dtUtc = dtUtc.ToUniversalTime();
            return dtUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        }

        public static DateTime FromIso(string iso)
        {
            return DateTime.Parse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
        }
    }
}
