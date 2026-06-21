using System;
using System.Threading.Channels;
using System.Threading.Tasks;
using CalcioClash.config;
using CalcioClash.data;

namespace CalcioClash.logic
{
    public class TokenRateLimiter
    {
        private int m_AvailableTokens;
        private readonly int r_DailyLimit;
        private int m_ExtraTokensUsed = 0;

        private readonly Channel<Func<Task>> r_SystemQueue;

        public TokenRateLimiter(int i_DailyLimit)
        {
            r_DailyLimit = i_DailyLimit;
            m_AvailableTokens = i_DailyLimit;
            r_SystemQueue = Channel.CreateUnbounded<Func<Task>>();

            Task.Run(ProcessQueueBackgroundAsync);
        }

        private int GetDynamicCrucialReserve()
        {
            int currentMonth = DateTime.UtcNow.Month;
            bool isTransferWindow = currentMonth == (int)Month.January ||
                                          (currentMonth >= (int)Month.June && currentMonth <= (int)Month.September);

            return isTransferWindow ? DiscordBotSettings.k_TransferWindowSystemReserve : DiscordBotSettings.k_RegularSeasonSystemReserve;
        }

        public async Task ExecuteRequestAsync(Func<Task> i_ApiCall, bool i_IsSystemTask = false)
        {
            int currentCrucialReserve = GetDynamicCrucialReserve();
            int maxExtraTokens = r_DailyLimit - currentCrucialReserve;

            if (m_AvailableTokens > 0)
            {
                if (!i_IsSystemTask)
                {
                    if (m_ExtraTokensUsed >= maxExtraTokens)
                    {
                        throw new Exception($"⚠️ Token limit reached for interactive commands today. Try again tomorrow! (Max allowed: {maxExtraTokens})");
                    }
                    m_ExtraTokensUsed++;
                }

                m_AvailableTokens--;
                await i_ApiCall();
            }
            else
            {
                if (i_IsSystemTask)
                {
                    await r_SystemQueue.Writer.WriteAsync(i_ApiCall);
                }
                else
                {
                    throw new Exception("⚠️ Complete token exhaustion. Try again tomorrow.");
                }
            }
        }

        private async Task ProcessQueueBackgroundAsync()
        {
            while (await r_SystemQueue.Reader.WaitToReadAsync())
            {
                while (r_SystemQueue.Reader.TryRead(out Func<Task> queuedRequest))
                {
                    while (m_AvailableTokens <= 0)
                    {
                        DateTime nowUtc = DateTime.UtcNow;
                        DateTime nextMidnightUtc = nowUtc.Date.AddDays(1);
                        TimeSpan timeUntilReset = nextMidnightUtc - nowUtc;

                        await Task.Delay(timeUntilReset.Add(TimeSpan.FromMinutes(1)));
                        ResetTokens();
                    }

                    m_AvailableTokens--;
                    try
                    {
                        await queuedRequest();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Queued request failed: {ex.Message}");
                    }
                }
            }
        }

        public void ResetTokens()
        {
            m_AvailableTokens = r_DailyLimit;
            m_ExtraTokensUsed = 0;
            Console.WriteLine(" Daily API tokens have been fully recharged!");
        }
    }
}