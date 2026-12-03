
const resetForm = document.getElementById("resetPasswordForm");

const params = new URLSearchParams(window.location.search);

const email = params.get("email");
const token = params.get("token");

const message = document.getElementById("resetPasswordMessage");
const button = document.getElementById("resetPasswordButton");

// Check whether the reset link contains the required details.
if (!email || !token) {
    message.textContent = "Invalid or incomplete password reset link.";
    message.style.color = "red";
    button.disabled = true;
}

resetForm.addEventListener("submit", async function (event) {
    event.preventDefault();

    const newPassword = document.getElementById("newPassword").value;
    const confirmPassword = document.getElementById("confirmPassword").value;

    message.textContent = "";

    if (!email || !token) {
        message.textContent = "Invalid password reset link.";
        return;
    }

    if (newPassword.length < 8) {
        message.textContent = "Password must contain at least 8 characters.";
        message.style.color = "red";
        return;
    }

    if (newPassword !== confirmPassword) {
        message.textContent = "Passwords do not match.";
        message.style.color = "red";
        return;
    }

    button.disabled = true;
    button.textContent = "Resetting Password...";

    try {
        const response = await fetch(
            "/api/PasswordReset/reset-password",
            {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    email: email,
                    token: token,
                    newPassword: newPassword,
                    confirmPassword: confirmPassword
                })
            }
        );

        const result = await response.json();

        if (!response.ok) {
            throw new Error(
                result.message || "Unable to reset password."
            );
        }

        message.textContent =
            "Password reset successfully! You can now log in.";

        message.style.color = "green";

        resetForm.reset();
        resetForm.style.display = "none";

    } catch (error) {
        message.textContent = error.message;
        message.style.color = "red";
    } finally {
        button.disabled = false;
        button.textContent = "Reset Password";
    }
});
