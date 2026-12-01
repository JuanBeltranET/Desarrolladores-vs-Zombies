using System;
using System.Collections;
using System.Collections.Generic;

namespace Project2
{
    public struct UsuarioRegistrado
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;

        public UsuarioRegistrado()
        {
        }
    }

    public struct RegistroZombiePartida
    {
        public string Tipo { get; set; }
        public int VidaActual { get; set; }
    }

    public struct RegistroDanoPartida
    {
        public int ValorDano { get; set; }
        public string ZonaImpacto { get; set; }
        public string TipoZombie { get; set; }
    }

    public struct RegistroEncuentroPartida
    {
        public int DistanciaInicial { get; set; }
        public string Resultado { get; set; }
        public string TipoZombie { get; set; }
    }

    public struct RegistroAccionPartida
    {
        // recurso_usado: 1=manzana, 2=pistola, 3=espada, 4=boost.
        // coordenadas codifica X * 1000 + Y para ajustarse al INT del esquema.
        public int RecursoUsado { get; set; }
        public int Coordenadas { get; set; }
    }

    /// <summary>
    /// Cola circular dinámica: conserva el orden FIFO y amplía su capacidad
    /// cuando se llena, por lo que nunca descarta registros de la partida.
    /// </summary>
    public sealed class ColaCircular<T> : IReadOnlyList<T>
    {
        private T[] elementos = new T[16];
        private int inicio;

        public int Count { get; private set; }

        public T this[int index]
        {
            get
            {
                ValidarIndice(index);
                return elementos[(inicio + index) % elementos.Length];
            }
            set
            {
                ValidarIndice(index);
                elementos[(inicio + index) % elementos.Length] = value;
            }
        }

        public void Add(T elemento)
        {
            if (Count == elementos.Length)
            {
                Ampliar();
            }

            elementos[(inicio + Count) % elementos.Length] = elemento;
            Count++;
        }

        public void Clear()
        {
            System.Array.Clear(elementos, 0, elementos.Length);
            inicio = 0;
            Count = 0;
        }

        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < Count; i++)
            {
                yield return this[i];
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void ValidarIndice(int index)
        {
            if ((uint)index >= (uint)Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private void Ampliar()
        {
            T[] nuevos = new T[checked(elementos.Length * 2)];
            for (int i = 0; i < Count; i++)
            {
                nuevos[i] = this[i];
            }

            elementos = nuevos;
            inicio = 0;
        }
    }
}
