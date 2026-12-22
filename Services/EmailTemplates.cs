using System.Net;

namespace KolevMetal.Services
{
    public static class EmailTemplates
    {
        public static string Create(
            string title,
            string content)
        {
            return $"""
                <!DOCTYPE html>
                <html lang="bg">
                <head>
                    <meta charset="UTF-8">
                </head>

                <body style="margin:0;
                             padding:25px;
                             background:#eeeeee;
                             font-family:Arial,sans-serif;">

                    <div style="max-width:600px;
                                margin:auto;
                                background:#101010;
                                color:#ffffff;">

                        <div style="padding:35px;
                                    text-align:center;
                                    background:#080808;
                                    border-bottom:3px solid #ff6a00;">

                            <h1 style="margin:0;
                                       font-size:30px;">

                                КОЛЕВ
                                <span style="color:#ff6a00;">
                                    МЕТАЛ
                                </span>

                            </h1>

                            <p style="color:#999999;
                                      font-size:12px;">

                                ТЕХНОЛОГИЯ. МЕТАЛ. КАЧЕСТВО.

                            </p>

                        </div>

                        <div style="padding:35px;
                                    line-height:1.8;">

                            <h2 style="color:#ff6a00;">
                                {WebUtility.HtmlEncode(title)}
                            </h2>

                            {content}

                            <p style="margin-top:30px;">
                                С уважение,<br>
                                Екипът на Колев Метал
                            </p>

                        </div>

                        <div style="padding:20px;
                                    text-align:center;
                                    background:#080808;
                                    color:#999999;
                                    font-size:12px;">

                            © {DateTime.UtcNow.Year} Колев Метал

                        </div>

                    </div>

                </body>
                </html>
                """;
        }

        public static string Encode(string? value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }
    }
}