function setCookie(cname, cvalue, exdays) {
    const d = new Date();
    d.setTime(d.getTime() + (exdays * 24 * 60 * 60 * 1000));
    let expires = "expires=" + d.toGMTString();
    document.cookie = cname + "=" + cvalue + ";" + expires + ";path=/";
}

function getCookie(cname) {
    let name = cname + "=";
    let decodedCookie = decodeURIComponent(document.cookie);
    let ca = decodedCookie.split(';');
    for (let i = 0; i < ca.length; i++) {
        let c = ca[i];
        while (c.charAt(0) == ' ') {
            c = c.substring(1);
        }
        if (c.indexOf(name) == 0) {
            return c.substring(name.length, c.length);
        }
    }
    return "";
}
var salt = "mySecretSalt";
$(document).ready(function () {
    setLoginDetails();
});
function setLoginDetails() {
    $("#CompanyCode").val(getCookie("companycode"));
    $("#EmailID").val(getCookie("EmailID"));
    let pass = getCookie("Password");
    if (pass != null && pass != "" && pass!=undefined) {
        pass = myDecipher(pass);
    }
    $("#Password").val(pass);
}

const cipher = salt => {
    const textToChars = text => text.split('').map(c => c.charCodeAt(0));
    const byteHex = n => ("0" + Number(n).toString(16)).substr(-2);
    const applySaltToChar = code => textToChars(salt).reduce((a, b) => a ^ b, code);

    return text => text.split('')
        .map(textToChars)
        .map(applySaltToChar)
        .map(byteHex)
        .join('');
}

const decipher = salt => {
    const textToChars = text => text.split('').map(c => c.charCodeAt(0));
    const applySaltToChar = code => textToChars(salt).reduce((a, b) => a ^ b, code);
    return encoded => encoded.match(/.{1,2}/g)
        .map(hex => parseInt(hex, 16))
        .map(applySaltToChar)
        .map(charCode => String.fromCharCode(charCode))
        .join('');
}

// To create a cipher
const myCipher = cipher(salt)

//Then cipher any text:
console.log(myCipher('the secret string'))

//To decipher, you need to create a decipher and use it:
const myDecipher = decipher(salt)
console.log(myDecipher("7c606d287b6d6b7a6d7c287b7c7a61666f"))

const decrypt = (salt, encoded) => {
    const textToChars = (text) => text.split("").map((c) => c.charCodeAt(0));
    const applySaltToChar = (code) => textToChars(salt).reduce((a, b) => a ^ b, code);
    return encoded
        .match(/.{1,2}/g)
        .map((hex) => parseInt(hex, 16))
        .map(applySaltToChar)
        .map((charCode) => String.fromCharCode(charCode))
        .join("");
};
$("#loginform").submit(function () {
    if ($("#id-rememberme").prop("checked") == true) {
        let companycode = $("#CompanyCode").val();
        let EmailID = $("#EmailID").val();
        let Password = $("#Password").val();
        setCookie("companycode", companycode, 30);
        setCookie("EmailID", EmailID, 30);
        setCookie("Password", myCipher(Password), 30);
    }
})