using System.Net.Sockets;
using System.Reflection;
using System.Security;
using System.Text;
using TIKSN.Shell;

namespace TIKSN.Maintenance;

internal sealed class MaintenanceSocketConsoleService : IConsoleService, IDisposable
{
    private StreamReader? reader;
    private Stream? connectionStream;
    private CancellationToken connectionCancellationToken;

    public string ReadLine(string promptMessage, ConsoleColor promptForegroundColor)
    {
        this.WritePrompt(promptMessage);
        return this.GetReader().ReadLine() ?? throw new EndOfStreamException();
    }

    public SecureString ReadPasswordLine(string promptMessage, ConsoleColor promptForegroundColor)
    {
        this.WritePrompt(promptMessage);
        var value = this.GetReader().ReadLine() ?? throw new EndOfStreamException();
        var secureValue = new SecureString();

        foreach (var character in value)
        {
            secureValue.AppendChar(character);
        }

        secureValue.MakeReadOnly();
        return secureValue;
    }

    public IDisposable RegisterCancellation(CancellationTokenSource cancellationTokenSource)
    {
        ArgumentNullException.ThrowIfNull(cancellationTokenSource);

        return this.connectionCancellationToken.Register(
            static state => ((CancellationTokenSource)state!).Cancel(),
            cancellationTokenSource);
    }

    public int UserPrompt(string message, params string[] options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Length == 0)
        {
            throw new ArgumentException("User prompt must contain at least one option.", nameof(options));
        }

        this.WriteLine(message);
        for (var index = 0; index < options.Length; index++)
        {
            this.WriteLine($"{index + 1}) {options[index]}");
        }

        while (true)
        {
            var answer = this.ReadLine("Select an option", ConsoleColor.Green);
            if (int.TryParse(answer, out var selectedOption) &&
                selectedOption > 0 &&
                selectedOption <= options.Length)
            {
                return selectedOption - 1;
            }

            for (var index = 0; index < options.Length; index++)
            {
                if (string.Equals(answer, options[index], StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            this.WriteError("Invalid option.");
        }
    }

    public void WriteError(string errorMessage) => this.WriteLine(errorMessage);

    public void WriteObject<T>(T value) => this.WriteObjects([value]);

    public void WriteObjects<T>(IEnumerable<T> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var items = values.ToArray();
        var properties = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0)
            .ToArray();

        if (typeof(T) == typeof(string) || properties.Length == 0)
        {
            foreach (var item in items)
            {
                this.WriteLine(item?.ToString() ?? string.Empty);
            }

            return;
        }

        this.WriteLine(string.Join("\t", properties.Select(property => property.Name)));
        foreach (var item in items)
        {
            this.WriteLine(string.Join("\t",
                properties.Select(property => property.GetValue(item)?.ToString() ?? string.Empty)));
        }
    }

    public void SetConnection(Socket socket, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(socket);
        if (this.connectionStream is not null)
        {
            throw new InvalidOperationException("A maintenance socket connection is already active.");
        }

        this.connectionStream = new NetworkStream(socket, ownsSocket: false);
        this.reader = new StreamReader(this.connectionStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false,
            bufferSize: 1024, leaveOpen: true);
        this.connectionCancellationToken = cancellationToken;
    }

    public void ClearConnection()
    {
        var activeReader = this.reader;
        var activeStream = this.connectionStream;
        this.reader = null;
        this.connectionStream = null;
        this.connectionCancellationToken = CancellationToken.None;
        activeReader?.Dispose();
        activeStream?.Dispose();
    }

    public void Dispose() => this.ClearConnection();

    private StreamReader GetReader() =>
        this.reader ?? throw new InvalidOperationException("No maintenance socket connection is active.");

    private Stream GetConnectionStream() =>
        this.connectionStream ?? throw new InvalidOperationException("No maintenance socket connection is active.");

    private void WritePrompt(string promptMessage)
    {
        this.Write($"{promptMessage}: ");
    }

    private void Write(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var stream = this.GetConnectionStream();
        stream.Write(bytes);
        stream.Flush();
    }

    private void WriteLine(string value) => this.Write($"{value}\n");
}
