using System;
using System.Collections.Generic;
using System.Globalization;
using MySqlConnector;

/*  * Clase para manejar la conexión a la base de datos y operaciones relacionadas.
 * Asegúrate de tener instalado el paquete NuGet MySqlConnector.
*/
/*
-- CÓDIGO SQL
CREATE DATABASE zombie_escape;

USE zombie_escape;

CREATE TABLE Datos_de_usuario (
    id_players INT AUTO_INCREMENT NOT NULL,
    nombre VARCHAR(50) NOT NULL,
    fecha_ingreso DATE NOT NULL,
    PRIMARY KEY (id_players)
);

CREATE TABLE Partidas (
    id_Partidas INT AUTO_INCREMENT NOT NULL,
    PRIMARY KEY (id_Partidas),
    fecha_fin DATE NOT NULL,
    fecha_inicio DATE NOT NULL,
    tiempo_supervivencia INT NOT NULL,
    nivel INT NOT NULL,
    id_players INT NOT NULL,
    FOREIGN KEY (id_players)
    REFERENCES Datos_de_usuario(id_players)
);

CREATE TABLE Catálogo_de_zombies (
    zombie_type_id INT AUTO_INCREMENT NOT NULL,
    vida_base INT NOT NULL,
    tipo_movimiento VARCHAR(50) NOT NULL,
    daño INT NOT NULL,
    nombre VARCHAR(50) NOT NULL,
    PRIMARY KEY (zombie_type_id)
);

CREATE TABLE Instancias_Activas_por_Sesion (
    id_ZombieInstances INT AUTO_INCREMENT NOT NULL,
    vida_actual INT NOT NULL,
    id_Partidas INT NOT NULL,
    PRIMARY KEY (id_ZombieInstances),
    FOREIGN KEY (id_Partidas) REFERENCES Partidas(id_Partidas)
);

CREATE TABLE Tabla_Intermedia_zombie (
    id_ZombieInstances INT NOT NULL,
    zombie_type_id INT NOT NULL,
    PRIMARY KEY (id_ZombieInstances, zombie_type_id),
    FOREIGN KEY (id_ZombieInstances) REFERENCES Instancias_Activas_por_Sesion(id_ZombieInstances),
    FOREIGN KEY (zombie_type_id) REFERENCES Catálogo_de_zombies(zombie_type_id)
);

CREATE TABLE Registro_de_Daño_Recibido (
    id_damage_log INT AUTO_INCREMENT NOT NULL,
    valor_daño INT NOT NULL,
    zona_impacto VARCHAR(50) NOT NULL,
    id_zombie INT NOT NULL,
    PRIMARY KEY (id_damage_log),
    FOREIGN KEY (id_zombie) REFERENCES Catálogo_de_zombies(zombie_type_id),
    id_Partidas INT NOT NULL,
    FOREIGN KEY (id_Partidas) REFERENCES Partidas(id_Partidas)
);

CREATE TABLE Registro_de_encuentros_jugador_zombie (
    id_encounters INT AUTO_INCREMENT NOT NULL,
    distancia_inicial INT NOT NULL,
    resultado VARCHAR(50) NOT NULL,
    id_Partidas INT NOT NULL,
    PRIMARY KEY (id_encounters),
    FOREIGN KEY (id_Partidas) REFERENCES Partidas(id_Partidas),
    id_zombie INT NOT NULL,
    FOREIGN KEY (id_zombie) REFERENCES Catálogo_de_zombies(zombie_type_id)
);

CREATE TABLE Acciones_del_Jugador (
    id_actions INT AUTO_INCREMENT NOT NULL,
    recurso_usado INT NOT NULL,
    coordenadas INT NOT NULL,
    id_Partidas INT NOT NULL,
    PRIMARY KEY (id_actions),
    FOREIGN KEY (id_Partidas) REFERENCES Partidas(id_Partidas)
);


CREATE TABLE Estado_final_de_la_partida (
    id_game_state INT AUTO_INCREMENT NOT NULL,
    puntaje_final INT NOT NULL,
    motivo_fin VARCHAR(50) NOT NULL,
    zombies_eliminados INT NOT NULL,
    id_Partidas INT NOT NULL,
    PRIMARY KEY (id_game_state),
    FOREIGN KEY (id_Partidas) REFERENCES Partidas(id_Partidas)
);
*/
namespace Project2
{
    public class ConexionBD
    {
        // Configuración habitual de XAMPP: MariaDB local, puerto 3306
        private readonly string cadenaConexion =
            "Server=127.0.0.1;" +
            "Port=3306;" +
            "Database=zombie_escape;" +
            "Uid=root;" +
            "Pwd=;" +
            "SslMode=None;" +
            "Character Set=utf8mb4;";

        public MySqlConnection ObtenerConexion()
        {
            return new MySqlConnection(cadenaConexion);
        }

        public int GuardarRegistro(
            string nombre,
            string fechaIngresoTexto)
        {
            const string formatoFecha = "yyyy-MM-dd";
            if (!DateTime.TryParseExact(
                    fechaIngresoTexto,
                    formatoFecha,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime fechaIngreso))
            {
                throw new ArgumentException("La fecha de ingreso debe tener el formato AAAA-MM-DD.");
            }

            using MySqlConnection conexion = ObtenerConexion();
            conexion.Open();

            const string consulta = @"
                INSERT INTO Datos_de_usuario
                    (nombre, fecha_ingreso)
                VALUES
                    (@nombre, @fechaIngreso);";

            using MySqlCommand comando = new MySqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@nombre", nombre);
            comando.Parameters.Add("@fechaIngreso", MySqlDbType.Date).Value = fechaIngreso.Date;
            comando.ExecuteNonQuery();
            return checked((int)comando.LastInsertedId);
        }

        public List<UsuarioRegistrado> ObtenerUsuariosRegistrados()
        {
            using MySqlConnection conexion = ObtenerConexion();
            conexion.Open();

            const string consulta = @"
                SELECT id_players, nombre
                FROM Datos_de_usuario
                ORDER BY id_players DESC;";
            using MySqlCommand comando = new MySqlCommand(consulta, conexion);
            using MySqlDataReader lector = comando.ExecuteReader();

            List<UsuarioRegistrado> usuarios = new List<UsuarioRegistrado>();
            while (lector.Read())
            {
                usuarios.Add(new UsuarioRegistrado
                {
                    Id = lector.GetInt32(0),
                    Nombre = lector.GetString(1)
                });
            }

            return usuarios;
        }

        public void EliminarUsuarioYDatos(int idJugador)
        {
            if (idJugador <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(idJugador));
            }

            using MySqlConnection conexion = ObtenerConexion();
            conexion.Open();
            using MySqlTransaction transaccion = conexion.BeginTransaction();

            try
            {
                void Ejecutar(string consulta)
                {
                    using MySqlCommand comando = new MySqlCommand(consulta, conexion, transaccion);
                    comando.Parameters.AddWithValue("@idJugador", idJugador);
                    comando.ExecuteNonQuery();
                }

                Ejecutar(@"
                    DELETE FROM Estado_final_de_la_partida
                    WHERE id_Partidas IN (
                        SELECT id_Partidas FROM Partidas WHERE id_players = @idJugador
                    );");
                Ejecutar(@"
                    DELETE FROM Acciones_del_Jugador
                    WHERE id_Partidas IN (
                        SELECT id_Partidas FROM Partidas WHERE id_players = @idJugador
                    );");
                Ejecutar(@"
                    DELETE FROM `Registro_de_Daño_Recibido`
                    WHERE id_Partidas IN (
                        SELECT id_Partidas FROM Partidas WHERE id_players = @idJugador
                    );");
                Ejecutar(@"
                    DELETE FROM `Registro_de_encuentros_jugador_zombie`
                    WHERE id_Partidas IN (
                        SELECT id_Partidas FROM Partidas WHERE id_players = @idJugador
                    );");
                Ejecutar(@"
                    DELETE relacion
                    FROM Tabla_Intermedia_zombie AS relacion
                    INNER JOIN Instancias_Activas_por_Sesion AS instancia
                        ON instancia.id_ZombieInstances = relacion.id_ZombieInstances
                    INNER JOIN Partidas AS partida
                        ON partida.id_Partidas = instancia.id_Partidas
                    WHERE partida.id_players = @idJugador;");
                Ejecutar(@"
                    DELETE instancia
                    FROM Instancias_Activas_por_Sesion AS instancia
                    INNER JOIN Partidas AS partida
                        ON partida.id_Partidas = instancia.id_Partidas
                    WHERE partida.id_players = @idJugador;");
                Ejecutar("DELETE FROM Partidas WHERE id_players = @idJugador;");
                Ejecutar("DELETE FROM Datos_de_usuario WHERE id_players = @idJugador;");

                transaccion.Commit();
            }
            catch
            {
                transaccion.Rollback();
                throw;
            }
        }

        public void GuardarPartida(
            int idJugador,
            DateTime fechaInicio,
            DateTime fechaFin,
            int tiempoSupervivencia,
            int nivel,
            int puntajeFinal,
            string motivoFin,
            int zombiesEliminados,
            IReadOnlyList<RegistroZombiePartida> zombies,
            IReadOnlyList<RegistroDanoPartida> danos,
            IReadOnlyList<RegistroEncuentroPartida> encuentros,
            IReadOnlyList<RegistroAccionPartida> acciones)
        {
            using MySqlConnection conexion = ObtenerConexion();
            conexion.Open();
            using MySqlTransaction transaccion = conexion.BeginTransaction();

            try
            {
                const string insertarPartida = @"
                    INSERT INTO Partidas
                        (fecha_fin, fecha_inicio, tiempo_supervivencia, nivel, id_players)
                    VALUES
                        (@fechaFin, @fechaInicio, @tiempo, @nivel, @idJugador);";

                using MySqlCommand comandoPartida = new MySqlCommand(insertarPartida, conexion, transaccion);
                comandoPartida.Parameters.Add("@fechaFin", MySqlDbType.Date).Value = fechaFin.Date;
                comandoPartida.Parameters.Add("@fechaInicio", MySqlDbType.Date).Value = fechaInicio.Date;
                comandoPartida.Parameters.AddWithValue("@tiempo", Math.Max(0, tiempoSupervivencia));
                comandoPartida.Parameters.AddWithValue("@nivel", nivel);
                comandoPartida.Parameters.AddWithValue("@idJugador", idJugador);
                comandoPartida.ExecuteNonQuery();
                int idPartida = checked((int)comandoPartida.LastInsertedId);

                Dictionary<string, int> idsZombie = new Dictionary<string, int>();
                foreach (string tipo in new[] { "Normal", "Salvaje", "Tanque" })
                {
                    idsZombie[tipo] = ObtenerIdTipoZombie(conexion, transaccion, tipo);
                }

                foreach (RegistroZombiePartida zombie in zombies)
                {
                    int idTipoZombie = idsZombie[zombie.Tipo];
                    const string insertarInstancia = @"
                        INSERT INTO Instancias_Activas_por_Sesion (vida_actual, id_Partidas)
                        VALUES (@vida, @idPartida);";
                    using MySqlCommand comandoInstancia = new MySqlCommand(insertarInstancia, conexion, transaccion);
                    comandoInstancia.Parameters.AddWithValue("@vida", Math.Max(0, zombie.VidaActual));
                    comandoInstancia.Parameters.AddWithValue("@idPartida", idPartida);
                    comandoInstancia.ExecuteNonQuery();
                    int idInstancia = checked((int)comandoInstancia.LastInsertedId);

                    const string insertarRelacion = @"
                        INSERT INTO Tabla_Intermedia_zombie (id_ZombieInstances, zombie_type_id)
                        VALUES (@idInstancia, @idTipoZombie);";
                    using MySqlCommand comandoRelacion = new MySqlCommand(insertarRelacion, conexion, transaccion);
                    comandoRelacion.Parameters.AddWithValue("@idInstancia", idInstancia);
                    comandoRelacion.Parameters.AddWithValue("@idTipoZombie", idTipoZombie);
                    comandoRelacion.ExecuteNonQuery();
                }

                foreach (RegistroDanoPartida dano in danos)
                {
                    const string insertarDano = @"
                        INSERT INTO `Registro_de_Daño_Recibido`
                            (`valor_daño`, zona_impacto, id_zombie, id_Partidas)
                        VALUES (@valor, @zona, @idZombie, @idPartida);";
                    using MySqlCommand comandoDano = new MySqlCommand(insertarDano, conexion, transaccion);
                    comandoDano.Parameters.AddWithValue("@valor", dano.ValorDano);
                    comandoDano.Parameters.AddWithValue("@zona", dano.ZonaImpacto);
                    comandoDano.Parameters.AddWithValue("@idZombie", idsZombie[dano.TipoZombie]);
                    comandoDano.Parameters.AddWithValue("@idPartida", idPartida);
                    comandoDano.ExecuteNonQuery();
                }

                foreach (RegistroEncuentroPartida encuentro in encuentros)
                {
                    const string insertarEncuentro = @"
                        INSERT INTO `Registro_de_encuentros_jugador_zombie`
                            (distancia_inicial, resultado, id_Partidas, id_zombie)
                        VALUES (@distancia, @resultado, @idPartida, @idZombie);";
                    using MySqlCommand comandoEncuentro = new MySqlCommand(insertarEncuentro, conexion, transaccion);
                    comandoEncuentro.Parameters.AddWithValue("@distancia", Math.Max(0, encuentro.DistanciaInicial));
                    comandoEncuentro.Parameters.AddWithValue("@resultado", encuentro.Resultado);
                    comandoEncuentro.Parameters.AddWithValue("@idPartida", idPartida);
                    comandoEncuentro.Parameters.AddWithValue("@idZombie", idsZombie[encuentro.TipoZombie]);
                    comandoEncuentro.ExecuteNonQuery();
                }

                foreach (RegistroAccionPartida accion in acciones)
                {
                    const string insertarAccion = @"
                        INSERT INTO Acciones_del_Jugador (recurso_usado, coordenadas, id_Partidas)
                        VALUES (@recurso, @coordenadas, @idPartida);";
                    using MySqlCommand comandoAccion = new MySqlCommand(insertarAccion, conexion, transaccion);
                    comandoAccion.Parameters.AddWithValue("@recurso", accion.RecursoUsado);
                    comandoAccion.Parameters.AddWithValue("@coordenadas", accion.Coordenadas);
                    comandoAccion.Parameters.AddWithValue("@idPartida", idPartida);
                    comandoAccion.ExecuteNonQuery();
                }

                const string insertarEstadoFinal = @"
                    INSERT INTO Estado_final_de_la_partida
                        (puntaje_final, motivo_fin, zombies_eliminados, id_Partidas)
                    VALUES (@puntaje, @motivo, @zombies, @idPartida);";
                using MySqlCommand comandoEstado = new MySqlCommand(insertarEstadoFinal, conexion, transaccion);
                comandoEstado.Parameters.AddWithValue("@puntaje", Math.Max(0, puntajeFinal));
                comandoEstado.Parameters.AddWithValue("@motivo", motivoFin);
                comandoEstado.Parameters.AddWithValue("@zombies", Math.Max(0, zombiesEliminados));
                comandoEstado.Parameters.AddWithValue("@idPartida", idPartida);
                comandoEstado.ExecuteNonQuery();

                transaccion.Commit();
            }
            catch
            {
                transaccion.Rollback();
                throw;
            }
        }

        private static int ObtenerIdTipoZombie(
            MySqlConnection conexion,
            MySqlTransaction transaccion,
            string tipo)
        {
            const string buscar = "SELECT zombie_type_id FROM `Catálogo_de_zombies` WHERE nombre = @nombre LIMIT 1;";
            using MySqlCommand comandoBuscar = new MySqlCommand(buscar, conexion, transaccion);
            comandoBuscar.Parameters.AddWithValue("@nombre", tipo);
            object idExistente = comandoBuscar.ExecuteScalar();
            if (idExistente != null && idExistente != DBNull.Value)
            {
                return Convert.ToInt32(idExistente, CultureInfo.InvariantCulture);
            }

            (int vida, string movimiento, int dano) = tipo switch
            {
                "Normal" => (2, "Perseguidor", 2),
                "Salvaje" => (3, "Perseguidor rapido", 1),
                "Tanque" => (5, "Perseguidor lento", 3),
                _ => throw new ArgumentOutOfRangeException(nameof(tipo))
            };

            const string insertar = @"
                INSERT INTO `Catálogo_de_zombies` (vida_base, tipo_movimiento, `daño`, nombre)
                VALUES (@vida, @movimiento, @dano, @nombre);";
            using MySqlCommand comandoInsertar = new MySqlCommand(insertar, conexion, transaccion);
            comandoInsertar.Parameters.AddWithValue("@vida", vida);
            comandoInsertar.Parameters.AddWithValue("@movimiento", movimiento);
            comandoInsertar.Parameters.AddWithValue("@dano", dano);
            comandoInsertar.Parameters.AddWithValue("@nombre", tipo);
            comandoInsertar.ExecuteNonQuery();
            return checked((int)comandoInsertar.LastInsertedId);
        }
    }
}
