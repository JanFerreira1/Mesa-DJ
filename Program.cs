using System;
using System.Collections.Generic;
using System.Threading;
using NAudio.Wave;

enum EstadoInstrumento
{
    Parado,
    Tocando,
    Pausado
}

class Instrumento
{
    private readonly string nome;
    private readonly string arquivo;
    private Thread? thread;
    private volatile bool executando;
    private volatile bool pausado;

    public EstadoInstrumento Estado { get; private set; }

    public Instrumento(string nome, string arquivo)
    {
        this.nome = nome;
        this.arquivo = arquivo;
        Estado = EstadoInstrumento.Parado;
    }

    public void Tocar()
    {
        if (Estado == EstadoInstrumento.Tocando)
        {
            Console.WriteLine($"{nome} já está tocando.");
            return;
        }

        if (thread == null || Estado == EstadoInstrumento.Parado)
        {
            executando = true;
            pausado = false;
            thread = new Thread(TocarLoop);
            thread.IsBackground = true;
            thread.Start();
        }
        else if (Estado == EstadoInstrumento.Pausado)
        {
            pausado = false;
        }

        Estado = EstadoInstrumento.Tocando;
        Console.WriteLine($"{nome} começou a tocar.");
    }

    private void TocarLoop()
    {
        try
        {
            using (var audioFile = new AudioFileReader(arquivo))
            using (var outputDevice = new WaveOutEvent())
            {
                outputDevice.Init(audioFile);

                while (executando)
                {
                    if (!pausado)
                    {
                        if (outputDevice.PlaybackState != PlaybackState.Playing)
                            outputDevice.Play();
                    }
                    else
                    {
                        if (outputDevice.PlaybackState == PlaybackState.Playing)
                            outputDevice.Pause();
                    }

                    // reinicia quando chega ao fim
                    if (audioFile.Position >= audioFile.Length)
                    {
                        audioFile.Position = 0;
                    }

                    Thread.Sleep(100);
                }

                outputDevice.Stop();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erro ao tocar {nome}: {ex.Message}");
        }
        finally
        {
            Estado = EstadoInstrumento.Parado;
        }
    }

    public void Pausar()
    {
        if (Estado == EstadoInstrumento.Tocando)
        {
            pausado = true;
            Estado = EstadoInstrumento.Pausado;
            Console.WriteLine($"{nome} foi pausado.");
        }
    }

    public void Parar()
    {
        if (Estado != EstadoInstrumento.Parado)
        {
            executando = false;
            thread?.Join();
            thread = null;
            Estado = EstadoInstrumento.Parado;
            Console.WriteLine($"{nome} foi parado.");
        }
    }
}

class Program
{
    static void Main()
    {
        var instrumentos = new Dictionary<string, Instrumento>
        {
            { "bateria", new Instrumento("Bateria", "samples/bateria.wav") },
            { "baixo", new Instrumento("Baixo", "samples/baixo.wav") },
            { "synth", new Instrumento("Synth", "samples/synth.wav") }
        };

        Console.Clear();
        Console.WriteLine("  =======================================================");
        Console.WriteLine("                   MESA DO DJ    ");
        Console.WriteLine("  =======================================================\n");
        Console.WriteLine("  Comandos disponíveis:\n");
        Console.WriteLine("  tocar  <instrumento>  → Inicia ou retoma um instrumento");
        Console.WriteLine("  pausar <instrumento>  → Pausa um instrumento");
        Console.WriteLine("  parar  <instrumento>  → Para um instrumento");
        Console.WriteLine("  sair                  → Encerra a mesa do DJ\n");

        while (true)
        {
            Console.Write("DJ > ");
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) continue;

            var partes = input.Split(' ');
            var comando = partes[0].ToLower();

            if (comando == "sair") break;

            if (partes.Length < 2)
            {
                Console.WriteLine("Você precisa especificar o instrumento.");
                continue;
            }

            var alvo = partes[1].ToLower();
            if (!instrumentos.ContainsKey(alvo))
            {
                Console.WriteLine($"Instrumento '{alvo}' não existe.");
                continue;
            }

            var instrumento = instrumentos[alvo];

            switch (comando)
            {
                case "tocar": instrumento.Tocar(); break;
                case "pausar": instrumento.Pausar(); break;
                case "parar": instrumento.Parar(); break;
                default: Console.WriteLine("Comando inválido."); break;
            }
        }

        Console.WriteLine("\nEncerrando a mesa do DJ...");
        foreach (var inst in instrumentos.Values) inst.Parar();
        Thread.Sleep(500);
    }
}
