
async function verifyEmail() {
    const message = document.getElementById("message");
    const loginLink = document.getElementById("loginLink");

    const params = new URLSearchParams(window.location.search);

    const email = params.get("email");
    const token = params.get("token");

    if (!email || !token) {
        message.textContent = "Invalid verification link.";
        return;
    }

    try {
        const response = await fetch(
            `/api/EmailVerification/verify?email=${encodeURIComponent(email)}&token=${encodeURIComponent(token)}`
        );

        const data = await response.json();

        message.textContent = data.message ||
            "Unable to verify your email.";

        if (response.ok) {
            loginLink.innerHTML =
                '<a href="/login.html">Go to Login</a>';
        }
    }
    catch (error) {
        message.textContent =
            "Unable to connect to the server. Please try again.";
    }
}

verifyEmail();
