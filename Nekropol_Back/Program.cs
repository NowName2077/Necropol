using Npgsql;
using System.Data;
using System;
namespace Nekropol_Back;

class Program
{
    static void Main(string[] args)
    {
        // Создаем экземпляр класса Program для вызова нестатического метода
        Program program = new Program();
        program.SqlConnectionReader("SELECT * FROM clients");

        program.InputData();
        
        program.SqlConnectionReader("SELECT * FROM clients");
        // Ждем ввода пользователя, чтобы консоль не закрылась сразу
        Console.WriteLine("\nНажмите любую клавишу для выхода...");
        Console.ReadKey();
    }

    private void InputData()
    {
        Console.WriteLine("\n--- ДОБАВЛЕНИЕ НОВОГО КЛИЕНТА ---");
        
            // Запрашиваем обязательные данные у пользователя
            Console.Write("Введите имя клиента (first_name): ");
            string firstName = Console.ReadLine();

            Console.Write("Введите фамилию клиента (last_name): ");
            string lastName = Console.ReadLine();

            Console.Write("Введите дату рождения (ГГГГ-ММ-ДД): ");
            DateTime birthDate;
            while (!DateTime.TryParse(Console.ReadLine(), out birthDate))
            {
                Console.Write("Неверный формат даты. Введите дату в формате ГГГГ-ММ-ДД: ");
            }

            Console.Write("Введите пол (M/F/O): ");
            string gender = Console.ReadLine().ToUpper();
            while (gender != "M" && gender != "F" && gender != "O")
            {
                Console.Write("Неверный пол. Введите M, F или O: ");
                gender = Console.ReadLine().ToUpper();
            }

            // Запрашиваем необязательные данные
            Console.Write("Введите отчество (middle_name, необязательно): ");
            string middleName = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(middleName)) middleName = null;

            Console.Write("Введите телефон (необязательно, но должен быть уникальным): ");
            string phone = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(phone)) phone = null;

            Console.Write("Введите email (необязательно, но должен быть уникальным): ");
            string email = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(email)) email = null;

            Console.Write("Введите ID филиала (branch_id, необязательно): ");
            string branchIdInput = Console.ReadLine();
            int? branchId = null;
            if (!string.IsNullOrWhiteSpace(branchIdInput) && int.TryParse(branchIdInput, out int tempBranchId))
            {
                branchId = tempBranchId;
            }

            Console.Write("Введите примечание (note, необязательно): ");
            string note = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(note)) note = null;

            CreateNewClient(firstName, lastName, birthDate ,gender, middleName, phone, email, branchIdInput, note);

    }

    string connectionString = "Server=localhost; Port=5432; Database=Necropol; UserId=postgres; Password=12345;";
    
    private void SqlConnectionReader(string request)
    {
        NpgsqlConnection sqlConnection = new NpgsqlConnection(connectionString);
        sqlConnection.Open();
        NpgsqlCommand command = new NpgsqlCommand();
        command.Connection = sqlConnection;
        command.CommandType = CommandType.Text;
        command.CommandText = request;
        
        NpgsqlDataReader dataReader = command.ExecuteReader();
        
        if (dataReader.HasRows)
        {
                            // Выводим названия колонок
                            for (int i = 0; i < dataReader.FieldCount; i++)
                            {
                                Console.Write(dataReader.GetName(i) + "\t");
                            }
                            Console.WriteLine();
                            Console.WriteLine(new string('-', 50));
                            
                            // Выводим данные построчно
                            while (dataReader.Read())
                            {
                                for (int i = 0; i < dataReader.FieldCount; i++)
                                {
                                    Console.Write(dataReader[i].ToString() + "\t");
                                }
                                Console.WriteLine();
                            }
        }
        Console.WriteLine("Запрос не вернул результатов.");
        command.Dispose();
        sqlConnection.Close();
    }
    
    private void CreateNewClient(string firstName, string lastName, DateTime birthDate, string gender,string middleName, string phone, string email, string branchId, string note)
    {

        
        // SQL-запрос для вставки новой записи
        string insertQuery = @"INSERT INTO clients (first_name, last_name, middle_name, birth_date, phone, email, gender, branch_id, note) 
                               VALUES (@first_name, @last_name, @middle_name, @birth_date, @phone, @email, @gender, @branch_id, @note)";

        NpgsqlConnection sqlConnection = new NpgsqlConnection(connectionString);
        sqlConnection.Open();
        NpgsqlCommand command = new NpgsqlCommand();
        command.Connection = sqlConnection;
        command.CommandText = insertQuery;
        // Добавляем параметры для защиты от SQL-инъекций
        command.Parameters.AddWithValue("@first_name", firstName);
        command.Parameters.AddWithValue("@last_name", lastName);
        command.Parameters.AddWithValue("@birth_date", birthDate);
        command.Parameters.AddWithValue("@gender", gender);
        // Обрабатываем необязательные параметры
        command.Parameters.AddWithValue("@middle_name", (object)middleName ?? DBNull.Value);
        command.Parameters.AddWithValue("@phone", (object)phone ?? DBNull.Value);
        command.Parameters.AddWithValue("@email", (object)email ?? DBNull.Value);
        command.Parameters.AddWithValue("@branch_id", (object)branchId ?? DBNull.Value);
        command.Parameters.AddWithValue("@note", (object)note ?? DBNull.Value);
                try
                {
                    // Выполняем запрос
                    int rowsAffected = command.ExecuteNonQuery();
                    
                    if (rowsAffected > 0)
                    {
                        Console.WriteLine("Новый клиент успешно добавлен!");
                    }
                    else
                    {
                        Console.WriteLine("Не удалось добавить клиента.");
                    }
                }
                catch (PostgresException ex) when (ex.SqlState == "23505") // Ошибка уникальности
                {
                    Console.WriteLine($"Ошибка: {ex.Message}");
                    Console.WriteLine("Возможно, клиент с таким телефоном или email уже существует.");
                }
                catch (PostgresException ex) when (ex.SqlState == "23503") // Ошибка внешнего ключа
                {
                    Console.WriteLine($"Ошибка: {ex.Message}");
                    Console.WriteLine("Указанный branch_id не существует.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при добавлении клиента: {ex.Message}");
                }
            
        
    }
}