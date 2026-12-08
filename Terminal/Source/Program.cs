using Common.Source.Core.Setting;
using Common.Source.Service.Streams.Text.Abstract;
using Common.Source.Service.Terminal;
using Common.Source.Service.Terminal.Support;

namespace Terminal.Source
{
    public class Program
    {
        [MTAThread]
        public static void Main(string[] options)
        {
            AppSetting.OnTerminal = true;
            CommandParser commandParser = new(options);
            TextStream textStream = TextStream.FromConsole();
            if (!TerminalInvoke.Invoke(commandParser, textStream).Success)
            {
                Environment.ExitCode = 1;
            }
            while (AppSetting.OnTerminal)
            {
                textStream.Write("HOST>\x20");
                commandParser = CommandParser.Create(textStream.ReadLine());
                TerminalInvoke.Invoke(commandParser, textStream);
            }
        }
    }
}