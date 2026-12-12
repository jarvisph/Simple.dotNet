using Newtonsoft.Json;
using Simple.Core.Domain.Enums;
using Simple.Core.Domain.Model;
using Simple.Core.Extensions;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Simple.Core.Http
{
    public static class HttpClientUtils
    {
        public static async Task<string> ReadWithCorrectEncoding(HttpResponseMessage response)
        {
            // 1. 先拿原始字节（此时已经解压完成）
            byte[] bytes = await response.Content.ReadAsByteArrayAsync();
            // 2. 获取正确的字符编码
            string charset = response.Content.Headers.ContentType?.CharSet;
            Encoding encoding = string.IsNullOrEmpty(charset)
                ? Encoding.UTF8
                : Encoding.GetEncoding(charset);

            return encoding.GetString(bytes);
        }
        private static Dictionary<string, string> ConvertHeaders(HttpResponseHeaders headers)
        {
            var result = new Dictionary<string, string>();
            foreach (var header in headers)
            {
                result[header.Key] = string.Join(", ", header.Value);
            }
            return result;
        }
        public static string Send(string jumpUrl, JumpModel jumpModel, out HttpResponseMessage message, out Dictionary<string, string> headers)
        {
            headers = new Dictionary<string, string>();
            string response;
            using (CancellationTokenSource cts = new CancellationTokenSource(jumpModel?.Proxy.Delay ?? TimeSpan.FromSeconds(10)))
            {
                using (HttpClient client = new HttpClient())
                {
                    StringContent content = new StringContent(JsonConvert.SerializeObject(jumpModel), Encoding.UTF8, ContentType.JSON.GetDescription());
                    message = client.PostAsync(jumpUrl, content).Result;
                    response = message.Content.ReadAsStringAsync().Result;
                    headers = ConvertHeaders(message.Headers);
                }
                return response;
            }
        }
        public static string Send(string jumpUrl, JumpModel jumpModel, HttpClientHandler handler, out HttpResponseMessage message, out Dictionary<string, string> headers)
        {
            headers = new Dictionary<string, string>();
            string response;
            using (CancellationTokenSource cts = new CancellationTokenSource(jumpModel?.Proxy.Delay ?? TimeSpan.FromSeconds(10)))
            {
                using (HttpClient client = new HttpClient(handler))
                {
                    StringContent content = new StringContent(JsonConvert.SerializeObject(jumpModel), Encoding.UTF8, ContentType.JSON.GetDescription());
                    message = client.PostAsync(jumpUrl, content).Result;
                    response = message.Content.ReadAsStringAsync().Result;
                    headers = ConvertHeaders(message.Headers);
                }
                return response;
            }
        }
        private static HttpClientHandler CreateHttpClientHandler(ProxySetting setting)
        {
            HttpClientHandler handler = new HttpClientHandler();

            // 始终忽略证书验证（根据你的需求）
            handler.ServerCertificateCustomValidationCallback += (sender, certificate, chain, sslPolicyErrors) => true;

            if (setting.Type != ProxyType.NGINX)
            {
                string proxyURL = setting.GetProxyUrl();
                WebProxy proxy = new()
                {
                    Address = new Uri(proxyURL),
                    Credentials = new NetworkCredential(setting.UserName, setting.Password)
                };
                handler.Proxy = proxy;
                handler.UseProxy = true;
            }

            return handler;
        }

        public static string Get(string url, ProxySetting setting, out HttpResponseMessage message)
        {
            HttpClientHandler handler = CreateHttpClientHandler(setting);
            using (CancellationTokenSource cts = new CancellationTokenSource(setting.Delay))
            {
                using (HttpClient client = new HttpClient(handler))
                {
                    message = client.GetAsync(url, cts.Token).Result;
                    return message.Content.ReadAsStringAsync().Result;
                }
            }
        }

        public static string Get(string url)
        {
            using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
            {
                using (HttpClient client = new HttpClient())
                {
                    var message = client.GetAsync(url, cts.Token).Result;
                    return message.Content.ReadAsStringAsync().Result;
                }
            }
        }

        public static string Post(string url, StringContent content, out HttpResponseMessage message)
        {
            using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
            {
                using (HttpClient client = new HttpClient())
                {
                    message = client.PostAsync(url, content, cts.Token).Result;
                    return message.Content.ReadAsStringAsync().Result;
                }
            }
        }

        public static string Post(string url, StringContent content, Dictionary<string, string> headers, out HttpResponseMessage message)
        {
            using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
            {
                using (HttpClient client = new HttpClient())
                {
                    foreach (var header in headers)
                    {
                        client.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
                    }
                    message = client.PostAsync(url, content, cts.Token).Result;
                    return message.Content.ReadAsStringAsync().Result;
                }
            }
        }

        public static byte[] SendToByte(string jumpUrl, JumpModel jumpModel, out HttpResponseMessage message, out Dictionary<string, string> headers)
        {
            headers = new Dictionary<string, string>();
            byte[] body;
            using (HttpClient client = new HttpClient())
            {
                StringContent content = new StringContent(JsonConvert.SerializeObject(jumpModel), Encoding.UTF8, ContentType.JSON.GetDescription());
                message = client.PostAsync(jumpUrl, content).Result;
                body = message.Content.ReadAsByteArrayAsync().Result;
                headers = ConvertHeaders(message.Headers);
            }
            return body;
        }
    }
}
