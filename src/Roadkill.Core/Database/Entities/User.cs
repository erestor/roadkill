using System;
using System.Text;
using System.Security.Cryptography;
using Roadkill.Core.Security;

namespace Roadkill.Core.Database
{
	/// <summary>
	/// A user object for use with the data store, whatever that might be (e.g. an RDMS or MongoDB)
	/// </summary>
	public class User : IDataStoreEntity
	{
		/// <summary>
		/// Gets or sets the activation key for the user.
		/// </summary>
		/// <value>
		/// The activation key.
		/// </value>
		public string ActivationKey { get; set; }

		/// <summary>
		/// Gets or sets the unique ID for the settings.
		/// </summary>
		/// <value>
		/// The identifier.
		/// </value>
		public Guid Id { get; set; }

		/// <summary>
		/// Gets or sets the email address for the user. This is used as the username or identifier 
		/// for the user.
		/// </summary>
		public string Email { get; set; }

		/// <summary>
		/// Gets or sets the firstname of the user.
		/// </summary>
		/// <value>
		/// The firstname.
		/// </value>
		public string Firstname { get; set; }

		/// <summary>
		/// Gets or sets a value indicating whether the user has editor rights for pages.
		/// </summary>
		/// <value>
		///   <c>true</c> if they are an editor; otherwise, <c>false</c>.
		/// </value>
		public bool IsEditor { get; set; }

		/// <summary>
		/// Gets or sets a value indicating whether the user has admin rights.
		/// </summary>
		/// <value>
		///   <c>true</c> if they have admin rights (which includes editor rights) otherwise, <c>false</c>.
		/// </value>
		public bool IsAdmin { get; set; }

		/// <summary>
		/// Gets or sets a value indicating whether the account has been activated.
		/// </summary>
		/// <value>
		///   <c>true</c> if the user is activated; otherwise, <c>false</c>.
		/// </value>
		public bool IsActivated { get; set; }

		/// <summary>
		/// Gets or sets the lastname of the user.
		/// </summary>
		/// <value>
		/// The lastname.
		/// </value>
		public string Lastname { get; set; }

		/// <summary>
		/// Gets the hashed password for the user. 
		/// </summary>
		/// <remarks>
		/// Use <see cref="SetPassword"/> to set the user's password, and 
		/// <see cref="User.HashPassword"/> to encrypt a plain text password for authentication with the salt and password.
		/// </remarks>
		public string Password { get; internal set; }

		/// <summary>
		/// Gets or sets the password reset key.
		/// </summary>
		/// <value>
		/// The password reset key, which is blank by default.
		/// </value>
		public string PasswordResetKey { get; set; }

		/// <summary>
		/// Do not use this property to set the password - use <see cref="SetPassword"/> instead. Use
		/// <see cref="HashPassword"/> for authentication with the salt and password.
		/// </summary>
		public string Salt { get; set; }

		/// <summary>
		/// This field is for page modifiedby/created by, and is a 'friendly' name. For windows auth the email field is used instead.
		/// </summary>
		public string Username { get; set; }

		/// <summary>
		/// The unique id for this object, this is the same as the <see cref="Id"/> property.
		/// </summary>
		public Guid ObjectId
		{
			get { return Id; }
			set { Id = value; }
		}

		/// <summary>
		/// Encrypts and sets the password for the user.
		/// </summary>
		/// <param name="password">The password in plain text format.</param>
		public void SetPassword(string password)
		{
			Salt = new Salt();
			Password = HashPassword(password, Salt);
		}

		/// <summary>
		/// The prefix of the passwords hashed with PBKDF2: "PBKDF2-SHA256${iterations}${base64 hash}". Passwords without it
		/// are the SHA1 hex hashes of Roadkill 2.x, which are still accepted and re-hashed at the next login.
		/// </summary>
		internal const string Pbkdf2Prefix = "PBKDF2-SHA256$";

		/// <summary>
		/// The PBKDF2 (HMAC-SHA256) iteration count for new password hashes (OWASP recommendation). Raising it makes the
		/// existing hashes be re-hashed at the users' next login.
		/// </summary>
		public static int Pbkdf2Iterations { get; set; } = 600000;

		private const int Pbkdf2HashSize = 32;

		/// <summary>
		/// Hashes a combination of the password and salt using PBKDF2 (HMAC-SHA256), for storing in <see cref="Password"/>.
		/// </summary>
		public static string HashPassword(string password, string salt)
		{
			return HashPbkdf2(password, salt, Pbkdf2Iterations);
		}

		/// <summary>
		/// Checks the password against the stored hash, in constant time. The hash is either PBKDF2 (see
		/// <see cref="HashPassword"/>) or the SHA1 hex hash of Roadkill 2.x.
		/// </summary>
		/// <param name="password">The password in plain text format.</param>
		/// <param name="needsRehash">True when the password is correct but its hash is outdated (SHA1, or fewer PBKDF2
		/// iterations than <see cref="Pbkdf2Iterations"/>): it should then be hashed again with <see cref="SetPassword"/>.</param>
		public bool VerifyPassword(string password, out bool needsRehash)
		{
			needsRehash = false;
			if (string.IsNullOrEmpty(Password) || password == null)
				return false;

			string expected;
			if (Password.StartsWith(Pbkdf2Prefix, StringComparison.Ordinal))
			{
				string[] parts = Password.Substring(Pbkdf2Prefix.Length).Split('$');
				if (parts.Length != 2 || !int.TryParse(parts[0], out int iterations) || iterations <= 0)
					return false;

				expected = HashPbkdf2(password, Salt, iterations);
				needsRehash = iterations < Pbkdf2Iterations;
			}
			else
			{
				expected = HashSha1(password, Salt);
				needsRehash = true;
			}

			bool isValid = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(Password));
			needsRehash &= isValid;
			return isValid;
		}

		private static string HashPbkdf2(string password, string salt, int iterations)
		{
			byte[] hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(salt ?? ""),
				iterations, HashAlgorithmName.SHA256, Pbkdf2HashSize);

			return Pbkdf2Prefix + iterations.ToString(System.Globalization.CultureInfo.InvariantCulture) + "$" + Convert.ToBase64String(hash);
		}

		/// <summary>
		/// The Roadkill 2.x hash: SHA1 of the password and salt as uppercase hex (ASP.NET
		/// FormsAuthentication.HashPasswordForStoringInConfigFile), only used to check the passwords not re-hashed yet.
		/// </summary>
		internal static string HashSha1(string password, string salt)
		{
			byte[] hash = SHA1.HashData(Encoding.UTF8.GetBytes(password + salt));
			return Convert.ToHexString(hash);
		}
	}
}
