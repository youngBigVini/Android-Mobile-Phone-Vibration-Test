using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NAudio.Wave;
using System.IO;

namespace Vibra_Monitor
{
    class Program
    {
        static void Main(string[] args)
        {

            var devices = WaveInEvent.DeviceCount;
           

            for (int i = 0; i < devices; i++)
            {
                var deviceInfo = WaveInEvent.GetCapabilities(i);
                Console.WriteLine($"Dispositivo {i}: {deviceInfo.ProductName}");
            }
            
            bool deviceConected = VibrationTester.IsDeviceConnected();
            
            var waveIn = new WaveInEvent
            {
                DeviceNumber = 0,
                WaveFormat = new WaveFormat(44100, 1) // 44.1kHz, mono
            };

            const double thresholdDb = -20.0; // Limiar para detectar vibração

            waveIn.DataAvailable += (s, a) =>
            {
                double rms, decibels;
                double result = AnalyzeBuffer(a.Buffer, a.BytesRecorded, thresholdDb, out rms, out decibels);

                if (!double.IsNaN(result))
                {
                    Console.WriteLine($"📈 Vibração detectada! ({decibels:F2} dB)");
                    if (VibrationTester.testOn)
                    {
                        VibrationTester.sumTestMeasurements += decibels;
                        VibrationTester.testMeasurements.Add($"Measurement {VibrationTester.counterVibraOn}: {decibels:F2}");
                        VibrationTester.counterVibraOn++;
                        
                    }
                }
                    
                else
                    Console.WriteLine($"📉 Sem vibração... ({decibels:F2} dB)");
            };

            var testRunning = VibrationTester.testOn;
            waveIn.StartRecording();
            
            while (true)
            {
                deviceConected = VibrationTester.IsDeviceConnected();
                var testOnline = VibrationTester.testOn;
                if (!testOnline && !deviceConected)
                {
                    testRunning = false;
                }

                if (deviceConected && !testRunning)
                {
                    testRunning = true;
                    Console.WriteLine($"Celular  conectado");
                    VibrationTester.VibraTest();
                }                
            }
        }
        public static double AnalyzeBuffer(byte[] buffer, int bytesRecorded, double thresholdDb, out double rms, out double decibels)
        {
            double sum = 0;

            for (int index = 0; index < bytesRecorded; index += 2)
            {
                short sample = (short)((buffer[index + 1] << 8) | buffer[index]);
                float sample32 = sample / 32768f;
                sum += sample32 * sample32;
            }

            rms = Math.Sqrt(sum / (bytesRecorded / 2));
            decibels = 20 * Math.Log10(rms);

            if (double.IsNegativeInfinity(decibels)) decibels = -100.0;

            return decibels > thresholdDb ? decibels : double.NaN;
        }
    
    }
}
