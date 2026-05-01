using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

/// <summary>
/// Envoi d’e-mails via SMTP. Utilise MailKit (TLS/AUTH corrects) — System.Net.Mail échoue souvent avec Gmail (5.7.0 Authentication Required).
/// </summary>
public class EmailService
{
    private readonly string _smtpServer;
    private readonly int _smtpPort;
    private readonly string _fromEmail;
    private readonly string _password;

    public EmailService(string smtpServer, int smtpPort, string fromEmail, string password)
    {
        _smtpServer = (smtpServer ?? string.Empty).Trim();
        _smtpPort = smtpPort;
        _fromEmail = (fromEmail ?? string.Empty).Trim();
        // Mot de passe d’application Gmail : 16 caractères sans espaces.
        _password = (password ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Trim();
    }

    public void SendEmail(string toEmail, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            throw new ArgumentException("Adresse destinataire vide.", nameof(toEmail));
        }

        if (string.IsNullOrWhiteSpace(_smtpServer))
        {
            throw new InvalidOperationException("Serveur SMTP non configuré.");
        }

        if (string.IsNullOrWhiteSpace(_fromEmail) || string.IsNullOrWhiteSpace(_password))
        {
            throw new InvalidOperationException(
                "Identifiants SMTP incomplets : renseignez l’e-mail expéditeur Gmail et le mot de passe d’application (compte avec validation en 2 étapes).");
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail.Trim()));
        message.Subject = subject ?? string.Empty;
        message.Body = new TextPart("html") { Text = body ?? string.Empty };

        using var client = new SmtpClient
        {
            Timeout = 120_000
        };

        // Réseaux restreints / pare-feu : la vérification de révocation (OCSP/CRL) échoue souvent sous Windows
        // (« La fonction de révocation n'a pas pu vérifier la révocation ») alors que le certificat est valide.
        // On garde la validation de chaîne TLS ; on désactive seulement la requête de révocation.
        client.CheckCertificateRevocation = false;

        // Auto : STARTTLS (587) ou SSL implicite (465) selon le port — adapté à Gmail.
        client.Connect(_smtpServer, _smtpPort, SecureSocketOptions.Auto);

        // Gmail : identifiant = adresse Gmail complète ; mot de passe = « mot de passe d'application » (16 caractères), pas le mot de passe du compte.
        try
        {
            client.Authenticate(_fromEmail, _password);
        }
        catch (Exception ex)
        {
            var hint = $"{ex.Message} {ex.InnerException?.Message}";
            if (hint.Contains("535", StringComparison.Ordinal)
                || hint.Contains("BadCredentials", StringComparison.OrdinalIgnoreCase)
                || hint.Contains("not accepted", StringComparison.OrdinalIgnoreCase)
                || hint.Contains("Username and Password", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Gmail a refusé l’authentification SMTP (535). Utilisez le mot de passe d’application Google pour ce compte (google.com → Compte → Sécurité → Validation en 2 étapes → Mots de passe des applications). " +
                    "Définissez Smtp:Password dans secrets utilisateur : dotnet user-secrets set \"Smtp:Password\" \"VOTRE_MOT_DE_PASSE_16_CARACTERES\". " +
                    "Smtp:User doit être exactement la même adresse Gmail que celle utilisée pour créer ce mot de passe.",
                    ex);
            }

            throw;
        }

        client.Send(message);
        client.Disconnect(true);
    }
}
