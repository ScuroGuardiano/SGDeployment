using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace DeploymentOnWebhook;

public static class ProcessExtensions
{
    extension(Process process)
    {
        public async Task WaitForExitAsync(TimeSpan timeout)
        {
            var cancellationTokenSource = new CancellationTokenSource(timeout);

            try
            {
                await process.WaitForExitAsync(cancellationTokenSource.Token);
            }
            catch (OperationCanceledException canceledException)
            {
                throw new TimeoutException(canceledException.Message, canceledException);
            }
        }
    }
}
