using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

class Program
{
    static Random rand = new Random();

    // Control de ejecucion de la simulación
    static bool simulacionActiva = true;

    static void Main()
    {
        Console.WriteLine("=== SIMULACIÓN AUTOBUSES ===");

        Console.Write("Ingrese la capacidad del autobús: ");
        int capacidadBus = int.Parse(Console.ReadLine());

        Console.Write("Ingrese la media del tiempo de viaje (en minutos): ");
        double mediaTiempoViaje = double.Parse(Console.ReadLine());

        Console.Write("Ingrese la desviación estándar del tiempo de viaje: ");
        double sigmaTiempoViaje = double.Parse(Console.ReadLine());

        int estacion1Pasajeros = 0;
        int estacion2Pasajeros = 0;
        int pasajerosEnBus = 0;
        int totalMontadosEst1 = 0;
        int totalMontadosEst2 = 0;
        int totalBajadosEst1 = 0;
        int totalBajadosEst2 = 0;
        int totalSeFueronEst1 = 0;
        int totalSeFueronEst2 = 0;

        List<int> historialEspera1 = new List<int>();
        List<int> historialEspera2 = new List<int>();

        DateTime horaActual = DateTime.Today.AddHours(6); // Hora inicial 6:00 AM
        int ciclo = 0;

        // --- Hilo secundario para control del usuario ---
        Thread hiloControl = new Thread(ControlarSimulacion);
        hiloControl.Start();

        Console.WriteLine("\n--- SIMULACIÓN INICIADA (Presione 'q' + Enter para detener) ---");

        while (simulacionActiva && horaActual.Hour < 18)
        {
            ciclo++;
            Console.WriteLine($"\n═══════════════════════════════════════════════════");
            Console.WriteLine($"CICLO {ciclo} - Hora: {horaActual:HH:mm}");
            Console.WriteLine($"═══════════════════════════════════════════════════");

            // ======= ESTACION 1 =======
            Console.WriteLine("\n--- ESTACIÓN 1 ---");

            // Llegadas de pasajeros
            int llegadasEst1 = Poisson(15);
            estacion1Pasajeros += llegadasEst1;
            Console.WriteLine($"[LLEGADAS] {llegadasEst1} personas llegaron a Estación 1");
            Console.WriteLine($"[ESPERA] Total esperando en Estación 1: {estacion1Pasajeros}");

            // Desercion (personas que se van por esperar mucho)
            int seVanEst1 = (int)(estacion1Pasajeros * 0.2);
            estacion1Pasajeros -= seVanEst1;
            totalSeFueronEst1 += seVanEst1;
            Console.WriteLine($"[DESISTEN] {seVanEst1} personas se fueron por la espera");

            // Procesamiento de la estacion
            var resultadoEst1 = ProcesarEstacion("Estación 1", estacion1Pasajeros, pasajerosEnBus, capacidadBus);
            pasajerosEnBus = resultadoEst1.pasajerosEnBus;
            estacion1Pasajeros = resultadoEst1.pasajerosEnEspera;
            totalMontadosEst1 += resultadoEst1.pasajerosSuben;
            totalBajadosEst1 += resultadoEst1.pasajerosBajan;

            historialEspera1.Add(estacion1Pasajeros);

            // Tiempo de viaje a estacion 2
            double tiempoViaje1 = CalcularTiempoViaje(mediaTiempoViaje, sigmaTiempoViaje);
            Console.WriteLine($"\n[VIAJE] Tiempo de recorrido a Estación 2: {tiempoViaje1:F1} minutos");
            horaActual = horaActual.AddMinutes(tiempoViaje1);
            Thread.Sleep(1000); // Pequeña pausa visual

            if (!simulacionActiva) break;

            // ======= ESTACIÓN 2 =======
            Console.WriteLine("\n--- ESTACIÓN 2 ---");

            // Llegadas de pasajeros
            int llegadasEst2 = Poisson(12);
            estacion2Pasajeros += llegadasEst2;
            Console.WriteLine($"[LLEGADAS] {llegadasEst2} personas llegaron a Estación 2");
            Console.WriteLine($"[ESPERA] Total esperando en Estación 2: {estacion2Pasajeros}");

            // Desercion
            int seVanEst2 = (int)(estacion2Pasajeros * 0.2);
            estacion2Pasajeros -= seVanEst2;
            totalSeFueronEst2 += seVanEst2;
            Console.WriteLine($"[DESISTEN] {seVanEst2} personas se fueron por la espera");

            // Procesamiento de la estacion
            var resultadoEst2 = ProcesarEstacion("Estación 2", estacion2Pasajeros, pasajerosEnBus, capacidadBus);
            pasajerosEnBus = resultadoEst2.pasajerosEnBus;
            estacion2Pasajeros = resultadoEst2.pasajerosEnEspera;
            totalMontadosEst2 += resultadoEst2.pasajerosSuben;
            totalBajadosEst2 += resultadoEst2.pasajerosBajan;

            historialEspera2.Add(estacion2Pasajeros);

            // Pasajeros que permanecen en el bus
            Console.WriteLine($"[MONTADAS] {pasajerosEnBus} personas continúan en el autobús");

            // Tiempo de viaje a estación 1
            double tiempoViaje2 = CalcularTiempoViaje(mediaTiempoViaje, sigmaTiempoViaje);
            Console.WriteLine($"\n[VIAJE] Tiempo de recorrido a Estación 1: {tiempoViaje2:F1} minutos");
            horaActual = horaActual.AddMinutes(tiempoViaje2);
            Thread.Sleep(1000);
        }

        MostrarEstadisticasFinales(
            historialEspera1, historialEspera2,
            totalMontadosEst1, totalMontadosEst2,
            totalBajadosEst1, totalBajadosEst2,
            totalSeFueronEst1, totalSeFueronEst2,
            capacidadBus
        );
    }

    static void ControlarSimulacion()
    {
        while (simulacionActiva)
        {
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true);
                if (key.KeyChar == 'q' || key.KeyChar == 'Q')
                {
                    simulacionActiva = false;
                    Console.WriteLine("\n\n[SIMULACIÓN DETENIDA POR EL USUARIO]");
                    break;
                }
            }
            Thread.Sleep(100);
        }
    }

    static (int pasajerosEnBus, int pasajerosEnEspera, int pasajerosSuben, int pasajerosBajan)
        ProcesarEstacion(string estacion, int pasajerosEnEspera, int pasajerosEnBus, int capacidadBus)
    {
        Console.WriteLine($"\n[PROCESANDO {estacion.ToUpper()}]");

        // Pasajeros que bajan (aleatorio)
        int pasajerosBajan = rand.Next(0, pasajerosEnBus + 1);
        pasajerosEnBus -= pasajerosBajan;
        Console.WriteLine($"[BAJAN] {pasajerosBajan} pasajeros bajaron del autobús");

        // Pasajeros que suben (hasta llenar el bus)
        int espacioDisponible = capacidadBus - pasajerosEnBus;
        int pasajerosSuben = Math.Min(espacioDisponible, pasajerosEnEspera);
        pasajerosEnBus += pasajerosSuben;
        pasajerosEnEspera -= pasajerosSuben;

        Console.WriteLine($"[SUBEN] {pasajerosSuben} pasajeros subieron al autobús");
        Console.WriteLine($"[ESPERA] Quedan {pasajerosEnEspera} personas esperando en {estacion}");
        Console.WriteLine($"[BUS] Total en autobús: {pasajerosEnBus}/{capacidadBus}");

        return (pasajerosEnBus, pasajerosEnEspera, pasajerosSuben, pasajerosBajan);
    }

    static int Poisson(double lambda)
    {
        double L = Math.Exp(-lambda);
        int k = 0;
        double p = 1.0;

        do
        {
            k++;
            p *= rand.NextDouble();
        } while (p > L);

        return k - 1;
    }

    static double CalcularTiempoViaje(double media, double sigma)
    {
        // Se usa una distribucion normal aproximada
        double variacion = sigma * (rand.NextDouble() - 0.5);
        double tiempo = Math.Max(1, media + variacion);
        return tiempo;
    }

    static void MostrarEstadisticasFinales(
        List<int> espera1, List<int> espera2,
        int montados1, int montados2,
        int bajados1, int bajados2,
        int seFueron1, int seFueron2,
        int capacidadBus)
    {
        Console.WriteLine("\n" + new string('=', 60));
        Console.WriteLine("           ESTADISTICAS FINALES DE LA SIMULACIÓN");
        Console.WriteLine(new string('=', 60));

        Console.WriteLine("\n--- PASAJEROS POR ESTACION ---");
        Console.WriteLine($"Estación 1 - Montados: {montados1}, Bajados: {bajados1}, Desistieron: {seFueron1}");
        Console.WriteLine($"Estación 2 - Montados: {montados2}, Bajados: {bajados2}, Desistieron: {seFueron2}");

        Console.WriteLine("\n--- NIVELES DE ESPERA PROMEDIO ---");
        Console.WriteLine($"Estación 1: {espera1.Average():F1} personas en promedio");
        Console.WriteLine($"Estación 2: {espera2.Average():F1} personas en promedio");

        Console.WriteLine("\n--- ANALISIS DE CAPACIDAD ---");
        double maxEspera = Math.Max(espera1.Max(), espera2.Max());
        double asientosRecomendados = capacidadBus + (maxEspera * 0.3);
        Console.WriteLine($"Máxima espera observada: {maxEspera} personas");
        Console.WriteLine($"Capacidad actual del bus: {capacidadBus} asientos");
        Console.WriteLine($"Capacidad recomendada: {Math.Ceiling(asientosRecomendados)} asientos");

        Console.WriteLine("\n--- EFICIENCIA DEL SISTEMA ---");
        int totalDesistieron = seFueron1 + seFueron2;
        int totalUtilizados = montados1 + montados2;
        Console.WriteLine($"Personas que desistieron: {totalDesistieron}");
        Console.WriteLine($"Tasa de desercion: {(double)totalDesistieron / (totalUtilizados + totalDesistieron):P1}");

        Console.WriteLine("\n" + new string('=', 60));
    }
}