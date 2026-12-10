using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace NN.Trainer;

public static class Program
{
    public const string DefaultDataDir = "data/mnist";
    public const string DefaultModelsDir = "models";

    private const string Help = """
        Usage: dotnet run --project NN.Trainer -- <command> [options]

        Commands:
          download   Download MNIST into the data folder and verify checksums
                       --data <dir>         default data/mnist

          train      Train a network and save the model
                       --res <n>            input resolution, 16 or 28        (default 16)
                       --layers <a,b,...>   hidden layer sizes                (default 20,20)
                       --epochs <n>         passes over the training set      (default 5)
                       --lr <x>             learning rate                     (default 0.1)
                       --seed <n>           random seed                       (default 42)
                       --init <mode>        ScaledNormal or Uniform           (default ScaledNormal)
                       --none-train <n>     generated "none" train samples    (default 6000)
                       --none-test <n>      generated "none" test samples     (default 1000)
                       --data <dir>         default data/mnist
                       --out <path>         default models/mnist<res>-<layers>-11.model.json

          eval       Evaluate a saved model on the test set
                       --model <path>       required
                       --none-test <n>      default 1000
                       --data <dir>         default data/mnist

        Run from the repository root, so the default paths resolve.
        """;

    public static async Task<int> Main(string[] args)
    {
        // Numbers are printed and parsed with a dot, whatever the system locale.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        try
        {
            CommandLine cl = new CommandLine(args);

            return cl.Command switch
            {
                "download" => await DownloadCommand.Run(cl),
                "train" => TrainCommand.Run(cl),
                "eval" => EvalCommand.Run(cl),
                "help" or "--help" or "-h" => PrintHelp(),
                _ => throw new UsageException($"Unknown command '{cl.Command}'."),
            };
        }
        catch (UsageException ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            Console.Error.WriteLine();
            Console.Error.WriteLine(Help);
            return 2;
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidDataException or NN.Model.ModelFormatException)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int PrintHelp()
    {
        Console.WriteLine(Help);
        return 0;
    }
}
