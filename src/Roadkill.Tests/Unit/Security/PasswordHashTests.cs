using System;
using NUnit.Framework;
using Roadkill.Core.Database;
using Roadkill.Core.Security;

namespace Roadkill.Tests.Unit.Security
{
	[TestFixture]
	[Category("Unit")]
	public class PasswordHashTests
	{
		// A Roadkill 2.x user: SHA1 hex hash of "password" + salt "1234567890".
		private const string LegacySalt = "1234567890";
		private const string LegacyHash = "C1CD20DA5452C0D370794759CD151058AC189F2C";

		[Test]
		public void setpassword_should_store_a_pbkdf2_hash_and_verify_it()
		{
			// Arrange
			var user = new User();

			// Act
			user.SetPassword("correct horse");

			// Assert
			Assert.That(user.Password, Does.StartWith("PBKDF2-SHA256$" + User.Pbkdf2Iterations + "$"));
			Assert.That(user.Salt, Has.Length.EqualTo(16));
			Assert.That(user.VerifyPassword("correct horse", out bool needsRehash), Is.True);
			Assert.That(needsRehash, Is.False);
			Assert.That(user.VerifyPassword("wrong horse", out _), Is.False);
		}

		[Test]
		public void the_same_password_should_get_different_hashes()
		{
			var user1 = new User();
			var user2 = new User();

			user1.SetPassword("password");
			user2.SetPassword("password");

			Assert.That(user1.Salt, Is.Not.EqualTo(user2.Salt));
			Assert.That(user1.Password, Is.Not.EqualTo(user2.Password));
		}

		[Test]
		public void legacy_sha1_hash_should_verify_and_need_a_rehash()
		{
			var user = new User() { Password = LegacyHash, Salt = LegacySalt };

			Assert.That(user.VerifyPassword("password", out bool needsRehash), Is.True);
			Assert.That(needsRehash, Is.True);
		}

		[Test]
		public void legacy_sha1_hash_with_a_wrong_password_should_fail_without_rehash()
		{
			var user = new User() { Password = LegacyHash, Salt = LegacySalt };

			Assert.That(user.VerifyPassword("wrongpassword", out bool needsRehash), Is.False);
			Assert.That(needsRehash, Is.False);
		}

		[Test]
		public void pbkdf2_hash_with_fewer_iterations_should_verify_and_need_a_rehash()
		{
			var user = new User();
			int iterations = User.Pbkdf2Iterations;
			try
			{
				User.Pbkdf2Iterations = 1000;
				user.SetPassword("password");
			}
			finally
			{
				User.Pbkdf2Iterations = iterations;
			}

			Assert.That(user.VerifyPassword("password", out bool needsRehash), Is.True);
			Assert.That(needsRehash, Is.True);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase("PBKDF2-SHA256$notanumber$abc")]
		[TestCase("PBKDF2-SHA256$1000")]
		public void invalid_stored_hash_should_fail(string storedHash)
		{
			var user = new User() { Password = storedHash, Salt = LegacySalt };

			Assert.That(user.VerifyPassword("password", out bool needsRehash), Is.False);
			Assert.That(needsRehash, Is.False);
		}

		[Test]
		public void authenticate_should_upgrade_a_legacy_hash_to_pbkdf2()
		{
			// Arrange
			var container = new MocksAndStubsContainer();
			var userService = new FormsAuthUserService(container.ApplicationSettings, container.UserRepository, container.PageRepository);
			var user = new User()
			{
				Id = Guid.NewGuid(),
				Email = "legacy@localhost",
				Username = "legacy",
				IsActivated = true,
				IsEditor = true,
				Password = LegacyHash,
				Salt = LegacySalt
			};
			container.UserRepository.Users.Add(user);

			// Act
			bool authenticated = userService.Authenticate("legacy@localhost", "password");

			// Assert
			Assert.That(authenticated, Is.True);
			User stored = container.UserRepository.GetUserByEmail("legacy@localhost");
			Assert.That(stored.Password, Does.StartWith("PBKDF2-SHA256$"));
			Assert.That(stored.Salt, Is.Not.EqualTo(LegacySalt));
			Assert.That(userService.Authenticate("legacy@localhost", "password"), Is.True);
			Assert.That(userService.Authenticate("legacy@localhost", "wrongpassword"), Is.False);
		}
	}
}
