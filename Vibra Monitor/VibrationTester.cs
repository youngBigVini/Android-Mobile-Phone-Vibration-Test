using System;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.Collections.Generic;

public class VibrationTester
{
    public static bool IsDeviceConnected()
    {
        string output = RunADBCommand("devices");
        return output.Contains("\tdevice");
    }

    public static string RunADBCommand(string command)
    {
        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = "adb",
            Arguments = command,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (Process process = Process.Start(psi))
        {
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return output;
        }
    }


    public static void ExecutarAdbShellComando(string comando)
    {
        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = "adb",
            Arguments = $"shell {comando}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (Process processo = Process.Start(psi))
        {
            string saida = processo.StandardOutput.ReadToEnd();
            string erro = processo.StandardError.ReadToEnd();
            processo.WaitForExit();

            Console.WriteLine("Saída:");
            Console.WriteLine(saida);

            if (!string.IsNullOrEmpty(erro))
            {
                Console.WriteLine("Erro:");
                Console.WriteLine(erro);
            }
        }
    }

    public static bool testOn;
    public static int counterVibraOff, counterVibraOn = 0;
    public static List<string> testMeasurements = new List<string>();
    public static double sumTestMeasurements;

    public static void VibraTest()
    {
        sumTestMeasurements = 0;
        string trackId = GetConnectedDeviceSerial();
        string modelName = GetDeviceModelName();

        Thread minhaThread = new Thread(() =>
        {
            Console.WriteLine("Thread iniciada...");
            Thread.Sleep(5000); 
            Console.WriteLine("Comando executado na thread!");
            ExecutarAdbShellComando("cqa_send -i TELL VIBRATORTEST TURN_OFF_VIBRATOR");
            testOn = false;
            if (counterVibraOn>6)
            {
                ExecutarAdbShellComando("cqa_send -i START TESTPATTERN_DRAWABLE");
                ExecutarAdbShellComando("cqa_send -i TELL TESTPATTERN_DRAWABLE ADD_DRAW_OBJECT CLEAR_DRAW_OBJECTS=TRUE DRAW_OBJECT_TYPE=RECTANGLE START_X=0 START_Y=0 STOP_X=100%% STOP_Y=100%% PAINT_COLOR_ARGB=FF00FF00 PAINT_STROKE_WIDTH=1 PAINT_STYLE=FILL_AND_STROKE");

                testMeasurements.Add($"Measurement Mean: {sumTestMeasurements/ counterVibraOn}");
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

                string testResultPath = @"C:\devProject\Vibra Monitor\Vibra Monitor\bin\Debug\TestData\"
                        + timestamp + "_" + trackId + "_" + modelName + "_VibrationTestResult.txt";

                //string testResultPath = @"C:\devProject\Vibra Monitor\Vibra Monitor\bin\Debug\TestData\"+ timestamp +"_" + trackId + "_" + modelName +"_VibrationTestResult.txt";
                string contentPath = string.Join("\n", testMeasurements);

                CreateTextFile(testResultPath, contentPath);

                //TransferAndRenameFile(testResultPath, "/sdcard/DCIM/", timestamp + "_" + trackId + "_" + modelName + "_VibrationTestResult.txt", "VibratorTestPassed.txt");
                PushFile("adb", @"C:\temp\VibraOk.txt", "/sdcard/DCIM/");
                bool deviceConected = IsDeviceConnected();
                while (deviceConected)
                {
                    
                }
                Console.WriteLine("Celular Desconectado!");
            }
            else
            {
                ExecutarAdbShellComando("cqa_send -i START TESTPATTERN_DRAWABLE");
                ExecutarAdbShellComando("cqa_send -i TELL TESTPATTERN_DRAWABLE ADD_DRAW_OBJECT CLEAR_DRAW_OBJECTS=TRUE DRAW_OBJECT_TYPE=RECTANGLE START_X=0 START_Y=0 STOP_X=100%% STOP_Y=100%% PAINT_COLOR_ARGB=FFFF0000 PAINT_STROKE_WIDTH=1 PAINT_STYLE=FILL_AND_STROKE");

            }
        });
        //begin test
        testOn = true;
        ExecutarAdbShellComando("cqa_send -i START TESTPATTERN_DRAWABLE");
        ExecutarAdbShellComando("cqa_send -i TELL TESTPATTERN_DRAWABLE ADD_DRAW_OBJECT CLEAR_DRAW_OBJECTS=TRUE DRAW_OBJECT_TYPE=RECTANGLE START_X=0 START_Y=0 STOP_X=100%% STOP_Y=100%% PAINT_COLOR_ARGB=FF0000FF PAINT_STROKE_WIDTH=1 PAINT_STYLE=FILL_AND_STROKE");
        ExecutarAdbShellComando("cqa_send -i START VIBRATORTEST");
        
        ExecutarAdbShellComando("cqa_send -i TELL VIBRATORTEST TURN_ON_VIBRATOR");

        minhaThread.Start();

        Console.WriteLine("Thread foi iniciada, mas o programa continua rodando...");

    }

    public static void CreateTextFile(string path, string content)
    {
        try
        {
            File.WriteAllText(path, content);
            Console.WriteLine($"File created successfully at: {path}");
            string tempPath = @"C:\temp\VibraOk.txt";
            File.Copy(path, tempPath, overwrite: true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating file: {ex.Message}");
        }
    }


    public static string GetConnectedDeviceSerial()
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "adb",
                Arguments = "devices",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(psi))
            {
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                // Procura a linha que contém "device" e ignora a primeira linha (cabeçalho)
                string[] linhas = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string linha in linhas)
                {
                    if (linha.Contains("device") && !linha.StartsWith("List of devices"))
                    {
                        string[] partes = linha.Split('\t');
                        if (partes.Length > 0)
                        {
                            return partes[0].Trim(); // retorna o serial
                        }
                    }
                }

                return null; // nenhum dispositivo encontrado
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erro ao executar adb devices: {ex.Message}");
            return null;
        }
    }


    public static string GetDeviceModelName()
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "adb",
                Arguments = "shell getprop ro.product.model",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(psi))
            {
                string output = process.StandardOutput.ReadToEnd().Trim();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (!string.IsNullOrEmpty(error))
                {
                    Console.WriteLine("Erro ao obter nome do modelo:");
                    Console.WriteLine(error);
                    return null;
                }

                return output;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exceção ao executar ADB: {ex.Message}");
            return null;
        }
    }


    public static void TransferAndRenameFile(string localFilePath, string remotePath, string remoteFileName, string newRemoteFileName)
    {
        string pushCommand = $"push \"{localFilePath}\" \"{remotePath}\"";
        string renameCommand = $"mv \"{remotePath}{remoteFileName}\" \"{remotePath}{newRemoteFileName}\"";
        Console.WriteLine(pushCommand);
        
        PushFile("adb", localFilePath, remotePath);

      
    }


    public static void PushFile(string adbPath, string localFilePath, string deviceDestinationPath)
    {
        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = adbPath,
                //Arguments = $"push \"C:\devProject\Vibra Monitor\Vibra Monitor\bin\Debug\TestData\20250815_110519_N7PE4K0030_moto edge (2022)_VibrationTestResult.txt\" \"/sdcard/DCIM/\"",
                Arguments = $"push \"{localFilePath}\" \"{deviceDestinationPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Console.WriteLine($"push '{localFilePath}' '{deviceDestinationPath}'");
            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();

                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();

                process.WaitForExit();

                Console.WriteLine("Output:");
                Console.WriteLine(output);

                if (!string.IsNullOrEmpty(error))
                {
                    Console.WriteLine("Error:");
                    Console.WriteLine(error);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception occurred: {ex.Message}");
        }
    }
    public static void RenameFileOnDevice(string oldDevicePath, string newDevicePath)
    {
        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "adb",
                Arguments = $"shell mv \"{oldDevicePath}\" \"{newDevicePath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(startInfo))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode == 0)
                {
                    Console.WriteLine("Arquivo renomeado com sucesso.");
                }
                else
                {
                    Console.WriteLine("Erro ao renomear arquivo:");
                    Console.WriteLine(error);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Exceção ao executar o comando ADB:");
            Console.WriteLine(ex.Message);
        }
    }


}





