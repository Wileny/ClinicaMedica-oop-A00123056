using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Npgsql;

Console.OutputEncoding = Encoding.UTF8;

// Cadena de conexión: cambie la contraseña (y el nombre de la base si usa otra)
const string connString =
    "Host=localhost;Port=5432;Database=clinica_medica;Username=postgres;Password=SU_CONTRASENA";

await using var conn = new NpgsqlConnection(connString);
try
{
    await conn.OpenAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"No se pudo conectar a PostgreSQL: {ex.Message}");
    return;
}

// Menú principal: se repite hasta elegir 0
bool salir = false;
while (!salir)
{
    Console.Clear();
    Console.WriteLine("==============================");
    Console.WriteLine("        CLÍNICA MÉDICA");
    Console.WriteLine("==============================");
    Console.WriteLine(" 1. Listar pacientes");
    Console.WriteLine(" 2. Buscar paciente por nombre o apellido");
    Console.WriteLine(" 3. Ver citas (JOIN)");
    Console.WriteLine(" 4. Estadística de citas por médico");
    Console.WriteLine(" 5. Agregar paciente");
    Console.WriteLine(" 6. Actualizar teléfono y ciudad de un paciente");
    Console.WriteLine(" 7. Eliminar paciente");
    Console.WriteLine(" 0. Salir");
    Console.WriteLine("==============================");
    Console.Write("Elija una opción: ");
    string opcion = (Console.ReadLine() ?? "").Trim();
    Console.WriteLine();

    try
    {
        switch (opcion)
        {
            case "1": await ListarPacientes(conn); break;
            case "2": await BuscarPacientes(conn); break;
            case "3": await VerCitas(conn); break;
            case "4": await EstadisticaPorMedico(conn); break;
            case "5": await AgregarPaciente(conn); break;
            case "6": await ActualizarPaciente(conn); break;
            case "7": await EliminarPaciente(conn); break;
            case "0":
                salir = true;
                Console.WriteLine("¡Hasta luego!");
                break;
            default:
                Console.WriteLine("Opción inválida. Escriba un número del 0 al 7.");
                break;
        }
    }
    catch (PostgresException ex)
    {
        // Errores de la base de datos (restricciones, llaves foráneas, etc.)
        Console.WriteLine($"Error de base de datos: {MensajeBD(ex)}");
    }
    catch (NpgsqlException ex)
    {
        // Errores de conexión
        Console.WriteLine($"Error de conexión con la base de datos: {ex.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error inesperado: {ex.Message}");
    }

    if (!salir)
    {
        Console.WriteLine();
        Console.Write("Presione Enter para volver al menú...");
        Console.ReadLine();
    }
}

// =====================================================================
// OPCIONES DEL MENÚ
// =====================================================================

// 1. Listar los registros de la tabla principal
async Task ListarPacientes(NpgsqlConnection con)
{
    const string sql = @"
        SELECT id_paciente, cedula, nombre || ' ' || apellido AS paciente,
               fecha_nacimiento, ciudad, seguro
        FROM pacientes
        ORDER BY id_paciente";

    await using var cmd = new NpgsqlCommand(sql, con);
    await using var reader = await cmd.ExecuteReaderAsync();
    await MostrarPacientes(reader);
}

// 2. Buscar con un parámetro
async Task BuscarPacientes(NpgsqlConnection con)
{
    string texto = LeerTexto("Nombre o apellido a buscar: ", 50);

    const string sql = @"
        SELECT id_paciente, cedula, nombre || ' ' || apellido AS paciente,
               fecha_nacimiento, ciudad, seguro
        FROM pacientes
        WHERE nombre ILIKE @texto OR apellido ILIKE @texto
        ORDER BY apellido, nombre";

    await using var cmd = new NpgsqlCommand(sql, con);
    cmd.Parameters.AddWithValue("texto", $"%{texto}%");   // el valor va como parámetro
    await using var reader = await cmd.ExecuteReaderAsync();
    Console.WriteLine();
    await MostrarPacientes(reader);
}

// 3. Consulta con JOIN: citas con paciente y médico
async Task VerCitas(NpgsqlConnection con)
{
    const string sql = @"
        SELECT c.id_cita, c.fecha_hora,
               p.nombre || ' ' || p.apellido AS paciente,
               m.nombre || ' ' || m.apellido AS medico,
               c.motivo, c.estado, c.costo
        FROM citas c
        INNER JOIN pacientes p ON p.id_paciente = c.id_paciente
        INNER JOIN medicos   m ON m.id_medico   = c.id_medico
        ORDER BY c.fecha_hora";

    await using var cmd = new NpgsqlCommand(sql, con);
    await using var reader = await cmd.ExecuteReaderAsync();

    Console.WriteLine("{0,-4} {1,-17} {2,-22} {3,-20} {4,-30} {5,-11} {6,9}",
        "ID", "Fecha y hora", "Paciente", "Médico", "Motivo", "Estado", "Costo");
    Console.WriteLine(new string('-', 120));

    bool hayDatos = false;
    while (await reader.ReadAsync())
    {
        hayDatos = true;
        Console.WriteLine("{0,-4} {1,-17} {2,-22} {3,-20} {4,-30} {5,-11} {6,9:N2}",
            reader.GetInt32(0),
            reader.GetDateTime(1).ToString("dd/MM/yyyy HH:mm"),
            Cortar(reader.GetString(2), 22),
            Cortar(reader.GetString(3), 20),
            Cortar(reader.GetString(4), 30),
            reader.GetString(5),
            reader.GetDecimal(6));
    }

    if (!hayDatos) Console.WriteLine("No hay citas registradas.");
}

// 4. Estadística: COUNT, SUM y AVG con GROUP BY
async Task EstadisticaPorMedico(NpgsqlConnection con)
{
    const string sql = @"
        SELECT m.nombre || ' ' || m.apellido AS medico,
               COUNT(c.id_cita)               AS citas_completadas,
               COALESCE(SUM(c.costo), 0)      AS total_facturado,
               COALESCE(AVG(c.costo), 0)      AS promedio
        FROM medicos m
        LEFT JOIN citas c ON c.id_medico = m.id_medico AND c.estado = 'Completada'
        GROUP BY m.id_medico, m.nombre, m.apellido
        ORDER BY total_facturado DESC, medico";

    await using var cmd = new NpgsqlCommand(sql, con);
    await using var reader = await cmd.ExecuteReaderAsync();

    Console.WriteLine("Citas completadas y facturación por médico");
    Console.WriteLine();
    Console.WriteLine("{0,-24} {1,10} {2,16} {3,14}", "Médico", "Citas", "Total RD$", "Promedio RD$");
    Console.WriteLine(new string('-', 68));

    while (await reader.ReadAsync())
    {
        Console.WriteLine("{0,-24} {1,10} {2,16:N2} {3,14:N2}",
            Cortar(reader.GetString(0), 24),
            reader.GetInt64(1),
            reader.GetDecimal(2),
            reader.GetDecimal(3));
    }
}

// 5. Agregar un registro (INSERT con parámetros)
async Task AgregarPaciente(NpgsqlConnection con)
{
    Console.WriteLine("--- Nuevo paciente ---");
    string cedula = LeerCedula("Cédula (11 dígitos, sin guiones): ");
    string nombre = LeerTexto("Nombre: ", 50);
    string apellido = LeerTexto("Apellido: ", 50);
    DateOnly nacimiento = LeerFecha("Fecha de nacimiento (dd/MM/yyyy): ");
    string sexo = LeerSexo("Sexo (M/F): ");
    string telefono = LeerTelefono("Teléfono (10 dígitos, ej. 809-555-0123): ");
    string ciudad = LeerTexto("Ciudad: ", 50);
    string seguro = LeerTexto("Seguro médico (Enter si no tiene): ", 40, obligatorio: false);
    if (seguro.Length == 0) seguro = "Ninguno";

    const string sql = @"
        INSERT INTO pacientes (cedula, nombre, apellido, fecha_nacimiento, sexo, telefono, ciudad, seguro)
        VALUES (@cedula, @nombre, @apellido, @nacimiento, @sexo, @telefono, @ciudad, @seguro)
        RETURNING id_paciente";

    await using var cmd = new NpgsqlCommand(sql, con);
    cmd.Parameters.AddWithValue("cedula", cedula);
    cmd.Parameters.AddWithValue("nombre", nombre);
    cmd.Parameters.AddWithValue("apellido", apellido);
    cmd.Parameters.AddWithValue("nacimiento", nacimiento);
    cmd.Parameters.AddWithValue("sexo", sexo);
    cmd.Parameters.AddWithValue("telefono", telefono);
    cmd.Parameters.AddWithValue("ciudad", ciudad);
    cmd.Parameters.AddWithValue("seguro", seguro);

    object? id = await cmd.ExecuteScalarAsync();
    Console.WriteLine();
    Console.WriteLine($"Paciente registrado correctamente con ID {id}.");
}

// 6. Actualizar un registro (UPDATE con parámetros)
async Task ActualizarPaciente(NpgsqlConnection con)
{
    Console.WriteLine("--- Actualizar paciente ---");
    int id = LeerEntero("ID del paciente a actualizar: ");
    string telefono = LeerTelefono("Nuevo teléfono (10 dígitos): ");
    string ciudad = LeerTexto("Nueva ciudad: ", 50);

    const string sql = @"
        UPDATE pacientes
        SET telefono = @telefono, ciudad = @ciudad
        WHERE id_paciente = @id";

    await using var cmd = new NpgsqlCommand(sql, con);
    cmd.Parameters.AddWithValue("telefono", telefono);
    cmd.Parameters.AddWithValue("ciudad", ciudad);
    cmd.Parameters.AddWithValue("id", id);

    int filas = await cmd.ExecuteNonQueryAsync();
    Console.WriteLine();
    Console.WriteLine(filas > 0
        ? "Paciente actualizado correctamente."
        : $"No existe ningún paciente con ID {id}.");
}

// 7. Eliminar un registro con confirmación (DELETE con parámetros)
async Task EliminarPaciente(NpgsqlConnection con)
{
    Console.WriteLine("--- Eliminar paciente ---");
    int id = LeerEntero("ID del paciente a eliminar: ");

    // Primero se busca el paciente para mostrar su nombre en la confirmación
    const string sqlBuscar = "SELECT nombre || ' ' || apellido FROM pacientes WHERE id_paciente = @id";
    string? nombreCompleto;
    await using (var cmdBuscar = new NpgsqlCommand(sqlBuscar, con))
    {
        cmdBuscar.Parameters.AddWithValue("id", id);
        nombreCompleto = (await cmdBuscar.ExecuteScalarAsync()) as string;
    }

    if (nombreCompleto is null)
    {
        Console.WriteLine($"No existe ningún paciente con ID {id}.");
        return;
    }

    Console.Write($"¿Seguro que desea eliminar a {nombreCompleto}? (S/N): ");
    string respuesta = (Console.ReadLine() ?? "").Trim().ToUpper();
    if (respuesta != "S")
    {
        Console.WriteLine("Operación cancelada. No se eliminó nada.");
        return;
    }

    const string sqlEliminar = "DELETE FROM pacientes WHERE id_paciente = @id";
    await using var cmd = new NpgsqlCommand(sqlEliminar, con);
    cmd.Parameters.AddWithValue("id", id);
    await cmd.ExecuteNonQueryAsync();   // si tiene citas, la llave foránea lanza un error controlado

    Console.WriteLine("Paciente eliminado correctamente.");
}

// =====================================================================
// FUNCIONES DE APOYO: SALIDA
// =====================================================================

// Muestra en columnas el resultado de una consulta de pacientes
async Task MostrarPacientes(NpgsqlDataReader reader)
{
    Console.WriteLine("{0,-4} {1,-12} {2,-26} {3,-11} {4,-22} {5}",
        "ID", "Cédula", "Paciente", "Nacimiento", "Ciudad", "Seguro");
    Console.WriteLine(new string('-', 95));

    bool hayDatos = false;
    while (await reader.ReadAsync())
    {
        hayDatos = true;
        Console.WriteLine("{0,-4} {1,-12} {2,-26} {3,-11} {4,-22} {5}",
            reader.GetInt32(0),
            reader.GetString(1),
            Cortar(reader.GetString(2), 26),
            reader.GetFieldValue<DateOnly>(3).ToString("dd/MM/yyyy"),
            Cortar(reader.GetString(4), 22),
            reader.GetString(5));
    }

    if (!hayDatos) Console.WriteLine("No se encontraron pacientes.");
}

// Recorta un texto largo para que no desordene las columnas
string Cortar(string texto, int max) =>
    texto.Length <= max ? texto : texto.Substring(0, max - 1) + "…";

// Traduce los errores de PostgreSQL a mensajes entendibles
string MensajeBD(PostgresException ex) => ex.SqlState switch
{
    "23503" => "No se puede completar la operación porque hay datos relacionados " +
               "(por ejemplo, el paciente tiene citas registradas).",
    "23505" => "Ya existe un registro con ese valor único (por ejemplo, la cédula está repetida).",
    "23514" => "Un dato no cumple las reglas de la tabla (restricción CHECK).",
    "23502" => "Falta un dato obligatorio.",
    "22001" => "Un texto es demasiado largo para el campo.",
    _ => ex.MessageText
};

// =====================================================================
// FUNCIONES DE APOYO: VALIDACIÓN DE ENTRADA
// =====================================================================

// Lee un texto; si es obligatorio no acepta vacío
string LeerTexto(string mensaje, int max, bool obligatorio = true)
{
    while (true)
    {
        Console.Write(mensaje);
        string texto = (Console.ReadLine() ?? "").Trim();

        if (texto.Length == 0)
        {
            if (!obligatorio) return "";
            Console.WriteLine("  El campo no puede estar vacío.");
            continue;
        }
        if (texto.Length > max)
        {
            Console.WriteLine($"  Máximo {max} caracteres.");
            continue;
        }
        return texto;
    }
}

// Lee un número entero positivo
int LeerEntero(string mensaje)
{
    while (true)
    {
        Console.Write(mensaje);
        string texto = (Console.ReadLine() ?? "").Trim();

        if (int.TryParse(texto, out int numero) && numero > 0) return numero;
        Console.WriteLine("  Escriba un número entero mayor que cero.");
    }
}

// Lee una fecha en formato dd/MM/yyyy que no sea futura
DateOnly LeerFecha(string mensaje)
{
    while (true)
    {
        Console.Write(mensaje);
        string texto = (Console.ReadLine() ?? "").Trim();

        if (!DateOnly.TryParseExact(texto, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out DateOnly fecha))
        {
            Console.WriteLine("  Fecha inválida. Use el formato dd/MM/yyyy (ej. 25/03/1990).");
            continue;
        }
        if (fecha > DateOnly.FromDateTime(DateTime.Today) || fecha.Year < 1900)
        {
            Console.WriteLine("  La fecha debe ser posterior a 1900 y no puede ser futura.");
            continue;
        }
        return fecha;
    }
}

// Lee una cédula de 11 dígitos
string LeerCedula(string mensaje)
{
    while (true)
    {
        Console.Write(mensaje);
        string texto = (Console.ReadLine() ?? "").Trim();

        if (Regex.IsMatch(texto, @"^\d{11}$")) return texto;
        Console.WriteLine("  La cédula debe tener exactamente 11 dígitos numéricos.");
    }
}

// Lee un teléfono de 10 dígitos y lo devuelve como 809-555-0123
string LeerTelefono(string mensaje)
{
    while (true)
    {
        Console.Write(mensaje);
        string texto = (Console.ReadLine() ?? "").Trim();
        string digitos = texto.Replace("-", "").Replace(" ", "");

        if (Regex.IsMatch(digitos, @"^\d{10}$"))
            return $"{digitos[..3]}-{digitos.Substring(3, 3)}-{digitos[6..]}";

        Console.WriteLine("  El teléfono debe tener 10 dígitos (ej. 8095550123).");
    }
}

// Lee el sexo: solo M o F
string LeerSexo(string mensaje)
{
    while (true)
    {
        Console.Write(mensaje);
        string texto = (Console.ReadLine() ?? "").Trim().ToUpper();

        if (texto == "M" || texto == "F") return texto;
        Console.WriteLine("  Escriba M o F.");
    }
}
