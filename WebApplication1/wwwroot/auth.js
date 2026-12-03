
const API_BASE_URL = "/api/Auth";

// Login and Registration elements
const loginForm = document.getElementById("loginForm");
const registerForm = document.getElementById("registerForm");

const loginTab = document.getElementById("loginTab");
const registerTab = document.getElementById("registerTab");

const authMessage = document.getElementById("authMessage");

// Forgot Password elements
const forgotPasswordLink = document.getElementById("forgotPasswordLink");
const forgotPasswordForm = document.getElementById("forgotPasswordForm");
const forgotPasswordMessage = document.getElementById("forgotPasswordMessage");
const forgotEmail = document.getElementById("forgotEmail");
const forgotPasswordButton = document.getElementById("forgotPasswordButton");
const backToLoginButton = document.getElementById("backToLoginButton");
const forgotPasswordContainer = document.querySelector(".forgot-password-container");

// Display authentication messages
function showMessage(message, isError = false) {
    authMessage.textContent = message;
    authMessage.style.color = isError ? "red" : "green";
}

// Switch to Login
loginTab.addEventListener("click", () => {
    loginForm.style.display = "block";
    registerForm.style.display = "none";
    forgotPasswordForm.style.display = "none";
    forgotPasswordContainer.style.display = "block";

    loginTab.classList.add("active");
    registerTab.classList.remove("active");

    showMessage("");
});

// Switch to Register
registerTab.addEventListener("click", () => {
    loginForm.style.display = "none";
    registerForm.style.display = "block";
    forgotPasswordForm.style.display = "none";
    forgotPasswordContainer.style.display = "none";

    registerTab.classList.add("active");
    loginTab.classList.remove("active");

    showMessage("");
});

// LOGIN
loginForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const email = document.getElementById("loginEmail").value.trim();
    const password = document.getElementById("loginPassword").value;

    try {
        showMessage("Logging in...");

        const response = await fetch(`${API_BASE_URL}/login`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({ email, password })
        });

        const data = await response.json();

        if (!response.ok) {
            throw new Error(data.message || "Login failed.");
        }

        sessionStorage.setItem("accessToken", data.token);
        sessionStorage.setItem("studentName", data.student.fullName);
        sessionStorage.setItem("studentEmail", data.student.email);

        showMessage("Login successful! Redirecting...");
        window.location.replace("/");

    } catch (error) {
        showMessage(error.message, true);
    }
});

// REGISTER
registerForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const fullName = document.getElementById("registerName").value.trim();
    const email = document.getElementById("registerEmail").value.trim();
    const password = document.getElementById("registerPassword").value;

    try {
        showMessage("Creating your account...");

        const response = await fetch(`${API_BASE_URL}/register`, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({ fullName, email, password })
        });

        const data = await response.json();

        if (!response.ok) {
            throw new Error(data.message || "Registration failed.");
        }

        registerForm.reset();

        showMessage(
            "Registration successful! Please check your email and click the verification link before logging in."
        );

    } catch (error) {
        showMessage(error.message, true);
    }
});

// OPEN FORGOT PASSWORD
forgotPasswordLink.addEventListener("click", (event) => {
    event.preventDefault();

    loginForm.style.display = "none";
    registerForm.style.display = "none";
    forgotPasswordForm.style.display = "block";
    forgotPasswordContainer.style.display = "none";

    showMessage("");
    forgotPasswordMessage.textContent = "";
});

// BACK TO LOGIN
backToLoginButton.addEventListener("click", () => {
    forgotPasswordForm.style.display = "none";
    loginForm.style.display = "block";
    registerForm.style.display = "none";
    forgotPasswordContainer.style.display = "block";

    forgotPasswordMessage.textContent = "";
});

// SEND PASSWORD RESET EMAIL
forgotPasswordForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const email = forgotEmail.value.trim();

    forgotPasswordButton.disabled = true;
    forgotPasswordButton.textContent = "Sending...";

    forgotPasswordMessage.textContent = "";

    try {
        const response = await fetch(
            "/api/PasswordReset/forgot-password",
            {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({ email })
            }
        );

        const result = await response.json();

        if (!response.ok) {
            throw new Error(result.message || "Request failed.");
        }

        forgotPasswordMessage.textContent = result.message;
        forgotPasswordMessage.style.color = "green";

        forgotPasswordForm.reset();

    } catch (error) {
        forgotPasswordMessage.textContent =
            "Unable to process your request. Please try again.";

        forgotPasswordMessage.style.color = "red";

    } finally {
        forgotPasswordButton.disabled = false;
        forgotPasswordButton.textContent = "Send Reset Link";
    }
});
