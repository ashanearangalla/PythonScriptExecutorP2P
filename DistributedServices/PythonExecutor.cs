using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IronPython.Hosting;
using Microsoft.Scripting.Hosting;

namespace DistributedServices
{
    public class PythonExecutor
    {
        public static string ExecutePythonBase64(string base64PythonCode)
        {
            // Decode the Base64 code to plain string
            byte[] pythonBytes = Convert.FromBase64String(base64PythonCode);
            string pythonCode = Encoding.UTF8.GetString(pythonBytes);

            // Create a Python engine
            ScriptEngine engine = Python.CreateEngine();

            // Redirect stdout to capture print outputs
            var outputStream = new MemoryStream();
            var writer = new StreamWriter(outputStream) { AutoFlush = true };
            engine.Runtime.IO.SetOutput(outputStream, writer);

            try
            {
                // Create a scope and execute
                ScriptScope scope = engine.CreateScope();
                engine.Execute(pythonCode, scope);

                // Read captured output
                outputStream.Position = 0;
                var reader = new StreamReader(outputStream);
                string result = reader.ReadToEnd();
                reader.Close();
                return result;
            }
            catch (Exception ex)
            {
                return $"Python execution error: {ex.Message}";
            }
        }
    }
}
