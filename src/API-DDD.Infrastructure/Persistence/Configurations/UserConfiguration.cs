using API_DDD.Domain.Aggregates.Users;
using API_DDD.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace API_DDD.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string EmailUniqueIndexName = "IX_Users_Email";
    public const string ExternalLoginUniqueIndexName = "IX_UserExternalLogins_Provider_ProviderUserId";

    private const string ExternalLoginOwnerKey = "UserId";
    public const string CpfUniqueIndexName = "IX_Users_CpfHash";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(user => user.Id);

        builder.Property(user => user.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(user => user.Surname)
            .IsRequired(false)
            .HasMaxLength(150);

        builder.Property(user => user.Email)
            .HasConversion(
                email => email.Value,
                value => Email.Create(value))
            .HasColumnName("Email")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(user => user.Password)
            .HasConversion(
                password => password!.Hash,
                hash => Password.FromHash(hash))
            .HasColumnName("PasswordHash")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.HasIndex(user => user.Email)
            .IsUnique()
            .HasDatabaseName(EmailUniqueIndexName);

        ConfigureVerificationCode(builder);
        ConfigureExternalLogins(builder);


        builder.Property(u => u.Phone)
            .HasConversion(phone => phone!.Value, value => PhoneNumber.Create(value))
            .HasColumnName("Phone")
            .HasMaxLength(11);

        builder.Property(u => u.BirthDate)
            .HasConversion(birthDate => birthDate!.Value, value => BirthDate.FromStorage(value))
            .HasColumnName("BirthDate");

        builder.OwnsOne(u => u.ProtectedCpf, cpf =>
        {
            cpf.Property(c => c.Encrypted).HasColumnName("CpfEncrypted").HasMaxLength(100);
            cpf.Property(c => c.Hash).HasColumnName("CpfHash").HasMaxLength(64);
            cpf.HasIndex(c => c.Hash)
                .IsUnique()
                .HasFilter("[CpfHash] IS NOT NULL") // many users without CPF are allowed
                .HasDatabaseName(CpfUniqueIndexName);
        });
    }

    private static void ConfigureVerificationCode(EntityTypeBuilder<User> builder)
    {
        // Same table (Users): the code is a Value Object, so it has no table or Id of its own.
        builder.OwnsOne(user => user.PendingVerificationCode, code =>
        {
            code.Property(verificationCode => verificationCode.CodeHash)
                .HasColumnName("VerificationCodeHash")
                .HasMaxLength(100);

            code.Property(verificationCode => verificationCode.ExpiresAt)
                .HasColumnName("VerificationCodeExpiresAt");

            code.Property(verificationCode => verificationCode.RemainingAttempts)
                .HasColumnName("VerificationCodeRemainingAttempts");

            code.Property(verificationCode => verificationCode.IssuedAt)
                .HasColumnName("VerificationCodeIssuedAt");
        });
    }

    private static void ConfigureExternalLogins(EntityTypeBuilder<User> builder)
    {
        builder.OwnsMany(user => user.ExternalLogins, externalLogins =>
        {
            externalLogins.ToTable("UserExternalLogins");

            externalLogins.WithOwner().HasForeignKey(ExternalLoginOwnerKey);
            externalLogins.HasKey(ExternalLoginOwnerKey, nameof(ExternalLogin.Provider));

            externalLogins.Property(login => login.Provider)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            externalLogins.Property(login => login.ProviderUserId)
                .HasMaxLength(255)
                .IsRequired();

            externalLogins.Property(login => login.LinkedAt)
                .IsRequired();

            externalLogins.HasIndex(login => new { login.Provider, login.ProviderUserId })
                .IsUnique()
                .HasDatabaseName(ExternalLoginUniqueIndexName);
        });

        builder.Property(user => user.ProfileImage)
            .HasConversion(image => image!.FileName, fileName => ProfileImage.Create(fileName))
            .HasColumnName("ProfileImageFileName")
            .HasMaxLength(ProfileImage.MaxFileNameLength);

        builder.Navigation(user => user.ExternalLogins)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}