////const { Alert } = require("../../lib/bootstrap/dist/js/bootstrap.bundle");
////const { hide } = require("@popperjs/core");
///travelboss

(function ($) {
    $.WebSite = function (p) {
        p = $.extend
            ({
                ServiceRootPath: '',
                SucessMsg: ''
            }, p);
        var WebSite = {
            config: {
                isPostBack: false,
                cache: false,
                type: 'POST',
                contentType: "application/json; charset=utf-8",
                data: { data: '' },
                dataType: 'json',
                baseURL: `${location.protocol}//${window.location.host}`,
                method: "",
                SucessMsg: p.SucessMsg
            },
            GetLanguageModelError: function (messagedata, msgtype) {
                var message;
                var languagemodel = window.localStorage.getItem('languagemodel');
                if (languagemodel !== undefined && languagemodel !== "" && languagemodel !== null) {
                    languagemodel = JSON.parse(languagemodel);
                    if (messagedata == 1) {
                        message = languagemodel.addedMessage;
                    } else if (messagedata == 2) {
                        message = languagemodel.updateMessage;
                    } else {
                        message = languagemodel.failedMessage;
                    }
                } else {
                    if (messagedata == 1) {
                        message = 'Your data has been Successfully Added'
                    } else if (messagedata == 2) {
                        message = 'Your changes have been successfully saved.'
                    } else {
                        message = 'Error !!! Something went wrong.'
                    }
                }


                var msgclass = "alert-danger";
                if (msgtype == 1) {
                    msgclass = "alert-success";
                }

                var alertmessage = `'<div class="alert ${msgclass} alert-dismissible text-center" style="text-align:center; font-size:17px;" role="alert">`;
                alertmessage += `<span class="closebtn" onclick="this.parentElement.style.display='none';">&times;</span>`;
                alertmessage += message + '</div>';
                $("#mastermsg").html(alertmessage);
                setTimeout(function () {
                    $('#mastermsg').html('');
                }, 1000);
            },
            DateUKtoUSA: function (dateString) {
                var splitDate = dateString.split('/');
                var month = splitDate[1] - 1; //Javascript months are 0-11

                var date = new Date(splitDate[2], month, splitDate[0]);
                return date;
            },
            DateAPIToItinerary: function (dateString) {

                let splitDate = dateString.split('T');
                let dates = splitDate[0].split('-');
                dates = dates[1] + '-' + dates[2] + '-' + dates[0];
                let date = moment(dates).format("DD-MMM-YYYY");
                return date;
            },
            //addpassenger
            addSelectedpassenger: function (data) {
                data = JSON.parse(data);
                $('#passanger-details-div').attr('style', '');

                $('#FlightTravellerDetailsGUID').val(data.flightTravellerDetailsGUID);
                $('#PassangerType').val(data.passangerType);

                $('#CountryofResidence').val(data.countryofResidence);
                $('#FirstName').val(data.firstName);

                $('#Title').val(data.title);
                $('#LastName').val(data.lastName);
                $('#PhoneNumber').val(data.phoneNumber);
                $('#DateOfBirth').val(data.dateOfBirth);
                $('#IdentityNo').val(data.identityNo);
                $('#PEmail').val(data.emailID);
                $('#ServiceRefNo').val(data.serviceRefNo);
                $('#PassportNo').val(data.passportNo);
                $('#PassportExpiry').val(data.passportExpiry);
                $('#IssuedCountry').val(data.issuedCountry);
                $('#Nationality').val(data.nationality);
                $('#PreferedMeal').val(data.preferedMeal);
                $('#PreferedSeat').val(data.preferedSeat);
                $('#SpecialRequest').val(data.specialRequest);
                $('#TravellerStatus').val(data.travellerStatus);
                if (data.travellerStatus) {
                    $('#TravellerStatus').prop('checked', true);
                }

                if (data.passangerType == "ADT") {
                    $("#IsLead").closest('.input-field').removeClass('hide');
                } else {
                    $("#IsLead").closest('.input-field').addClass('hide');
                }
                $('#IsLead').val(data.isLead);
                if (data.isLead) {
                    $('#IsLead').attr('checked', true);
                } else {
                    $('#IsLead').attr('checked', false);
                }

                let i = 0;
                $(data.membershipDetails).each(function () {
                    if (this.airlineCode == "null" || this.airlineCode == null) {
                        this.airlineCode = "";
                    }

                    if (this.membershipNumber == "null" || this.membershipNumber == null) {
                        this.membershipNumber = "";
                    }
                    $('#id_air_member_' + i).val(this.airlineCode);
                    $('#id_member_' + i).val(this.membershipNumber);
                    i++;
                });
                //for (let i = 0; i < totalmembershipcount; i++) {
                //    let airline = $(this).attr('data-airline' + i);
                //    if (airline == "null" || airline == null) {
                //        airline = "";
                //    }
                //    let membershipdetail = $(this).attr('data-membershipNumber' + i);
                //    if (membershipdetail == "null" || airline == null) {
                //        membershipdetail = "";
                //    }
                //    $('#id_air_member_' + i).val(airline);
                //    $('#id_member_' + i).val(membershipdetail);
                //}
                WebSite.ActiveField();
                $("select").material_select();
                $("#passengerlist_search").css('display', 'none');
            },
            parseAttr: function (form, e, sendretrndata) {
                let retrndata = true;
                $('input[type=password], input[type=radio],input[type=time],input[type=date],input[type=email],input[type=text],textarea,input[type=number],select,input[type=hidden]', $(form)).each(function () {
                    let id = $(this).attr('id');
                    let label = $('label[for="' + id + '"]', $(form));
                    let text = label.html();
                    // console.log(text);
                    if ($(this).hasClass('select-dropdown')) {
                        return;
                    }
                    let hasrequired = $(this).attr('required');
                    //if ($(this).attr('type') == "number") {
                    //    if (hasrequired == undefined) {
                    //        $(this).removeAttr('data-val');
                    //    }
                    //}
                    //let dataval = $(this).attr('data-val');
                    //if (dataval == "true" && hasrequired == undefined) {
                    //    hasrequired = 'required';
                    //}
                    if (hasrequired === 'required') {
                        label.find('span').remove();
                        label.append('<span style="color:red;" class="req-flag"> *</span>');
                        $(this).parent().find('.field-validation-error').remove();
                    }
                    if (hasrequired === 'required') {

                        if (this.nodeName === "SELECT") {
                            let val = $(this).val();
                            /* 'all branch Name' branch id value is empty guid so i just remove the validation for empty guid
                            /*  if (val === "0" || val == '00000000-0000-0000-0000-000000000000' || val == '') {*/
                            if (val === "0" || val == '') {
                                retrndata = false;
                                e.preventDefault();
                                $(this).parent().find('input').addClass('select-dropdown-error');
                                let inputname = $(this).parent().find('input').val();
                                inputname = inputname.replace('*', '');
                                $(this).closest('.input-field').find('label').find('span').remove();
                                $(this).closest('.input-field').find('label').append('<span style="color:red;" class="req-flag"> *</span>');
                                $(this).closest('.input-field').append(`<span class="field-validation-error"  data-valmsg-replace="true">The  ${inputname} field is required.</span>`);
                                WebSite.hideLoader();
                            }
                        }
                        else {
                            if ($(this).attr('maxlength') != undefined && $(this).attr('maxlength') < $(this).val().length) {
                                retrndata = false;
                                e.preventDefault();
                                let inputname = $(this).parent().find('label').html();
                                inputname = inputname.replace('*', '');
                                WebSite.hideLoader();
                                $(this).closest('div')
                                    .append(`<span class="field-validation-error"  data-valmsg-replace="true">This field must be less than or equals to ${length}</span>`);
                                label.find('span').remove();
                                label.append('<span style="color:red;" class="req-flag"> *</span>');
                            }
                            else if ($(this).attr('max') != undefined && $(this).attr('max') < $(this).val().length) {
                                retrndata = false;

                                e.preventDefault();
                                let inputname = $(this).parent().find('label').html();
                                let length = $(this).attr('max');
                                inputname = inputname.replace('*', '');
                                WebSite.hideLoader();
                                $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The field  ${inputname} must be  Maximum of ${length} .</span>`);

                            } else if ($(this).val().length == 0) {

                                let inputname = $(this).parent().find('label').html();
                                if (inputname != undefined) {
                                    retrndata = false;
                                    e.preventDefault();
                                    inputname = inputname.replace('*', '');
                                    WebSite.hideLoader();
                                    $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The  ${inputname} field is required.</span>`);
                                    label.find('span').remove();
                                    label.append('<span style="color:red;" class="req-flag"> *</span>');
                                }

                            }
                        }
                        if ($(this).attr('max') != undefined && parseInt($(this).attr('max')) < parseInt($(this).val())) {
                            retrndata = false;
                            e.preventDefault();
                            let inputname = $(this).parent().find('label').html();
                            let length = $(this).attr('max');
                            inputname = inputname.replace('*', '');
                            WebSite.hideLoader();
                            $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The field  ${inputname} must be  Maximum of ${length} .</span>`);

                        }
                    }
                    else if ($(this).attr('maxlength') != undefined && $(this).attr('maxlength') < $(this).val().length) {
                        retrndata = false;
                        e.preventDefault();
                        let inputname = $(this).parent().find('label').html();
                        let length = $(this).attr('maxlength');
                        inputname = inputname.replace('*', '');
                        WebSite.hideLoader();
                        $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The field  ${inputname} must be  of ${length} length .</span>`);
                    }
                    else if ($(this).attr('max') != undefined && $(this).attr('max') < $(this).val() && $(this).val() > 100) {
                        retrndata = false;
                        e.preventDefault();
                        let inputname = $(this).parent().find('label').html();
                        let length = $(this).attr('max');
                        inputname = inputname.replace('*', '');
                        WebSite.hideLoader();
                        $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The field  ${inputname} must be  Maximum of ${length} .</span>`);
                    }
                    else if ($(this).attr('min') != undefined && $(this).attr('min') > $(this).val()) {
                        retrndata = false;
                        e.preventDefault();
                        let inputname = $(this).parent().find('label').html();
                        let length = $(this).attr('min');
                        inputname = inputname.replace('*', '');
                        WebSite.hideLoader();
                        $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The field  ${inputname} must be  minimum of ${length} .</span>`);
                    }

                    //$(this).attr('data-val', true);
                    if ($(this).attr('type') === 'Email' || $(this).attr('type') === 'email') {
                        $(this).attr('data-val-email', 'Not a valid email address.');
                        $(this).attr('data-val-regex', 'Not a valid email address.');
                        let email = $(this).val();
                        let hasrequired = $(this).attr('required');

                        if (hasrequired === 'required') {
                            if (!ValidateEmail(email)) {
                                retrndata = false;
                                e.preventDefault();
                                let inputname = $(this).closest('div').find('label').html();
                                WebSite.hideLoader();
                                $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The field  ${inputname} must be a email address.</span>`);
                                return;
                            }
                        }
                    }

                    if ($(this).attr('type') === 'number') {
                        if ($(this).val() == "" || $(this).val() == 0) {
                            $(this).val(0);
                        }
                        //$(this).attr('data-val-number', 'The field ' + text + ' must be a number.');
                    }
                    if ($(this).attr('type') === 'radio') {
                        let required = $(this).attr('required');
                        if (required == "required") {
                            let name = $(this).attr('name');
                            let checked = $(`input[name=${name}]`).is(":checked");
                            if (!checked) {
                                let inputname = $(this).parent().find('label').html();
                                $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The  ${inputname} field is required.</span>`);
                            } else {
                                $(this).addClass('valid');
                                $(this).removeAttr('data-val-required');
                                $(this).attr('data-val', false);
                                $(this).removeAttr('required');
                            }

                        } else {
                            $(this).addClass('valid');
                            $(this).removeAttr('data-val-required');
                            $(this).attr('data-val', false);
                            $(this).removeAttr('required');
                            $(this).removeAttr('aria-describedby');
                            $(this).removeClass('input-validation-error');
                        }

                    }
                    if (($(this).attr('data-val-length-min') !== undefined)) {
                        let length = $(this).attr('data-val-length-min');
                        let val = $(this).val();
                        if (val.length > 0 && val.length < length) {
                            let label = $(this).parent().find('label').text();
                            WebSite.hideLoader();
                            $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">${label.replace('*', '')} Length must be ${length} character long</span>`);
                        }

                    }
                    if (($(this).attr('type') === 'password') && ($(this).attr('data-val-equalto-other') !== undefined)) {
                        let val = $(this).attr('data-val-equalto-other');
                        val = val.replace('*.', '');
                        let confirmpassword = $(this).val();
                        let password = $("#" + val).val();
                        if (password !== confirmpassword) {
                            WebSite.hideLoader();
                            $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">New password and confirm password doesnot match</span>`);
                        }
                    }

                    if ($(this).attr('data-req') && ($(this).attr('type') === 'email')) {
                        label.append('<span style="color:red;" class="req-flag"> *</span>');
                        $(this).parent().find('.field-validation-error').remove();
                    }
                    $('.multiple-select-dropdown>li>span>label>span').remove();
                    if (hasrequired === "required" && ($(this).attr('type') === 'Email' || $(this).attr('type') === 'email')) {
                        let inputname = $(this).parent().find('label').html();
                        if (inputname === undefined) {
                            inputname = "";
                        }
                        if ($(this).parent().find('span').html() === "") {
                            WebSite.hideLoader();
                            $(this).parent().append(`<span class="field-validation-error"  data-valmsg-replace="true">The field  ${inputname} must be a email address.</span>`);
                        }

                    }
                });
                if (sendretrndata) {
                    return retrndata;
                }

                //$(this).change(function () {
                //    $(this).closest('div').find('label').find('span').removeClass('req-flag');
                //});
                setTimeout(function () {
                    $(form).removeData('validator');
                    $(form).removeData('unobtrusiveValidation');
                    $.validator.unobtrusive.parse($(form));
                }, 200);

            },
            setForm: function (form) {
                $('input[type=password],input[type=radio],input[type=time],input[type=date],input[type=email],input[type=text],textarea,input[type=number],select,input[type=hidden]', $(form)).each(function () {
                    let id = $(this).attr('id');
                    let label = $('label[for="' + id + '"]', $(form));
                    let text = label.html();
                    if (text != undefined) {
                        text = text.replace('*', '');
                        label.html(text);
                    }
                    if ($(this).attr('type') === 'radio') {
                        let required = $(this).attr('required');
                        if (required == "required") {
                            let name = $(this).attr('name');
                            let checked = $(`input[name=${name}]`).is(":checked");
                            if (checked) {
                                $(this).removeAttr('data-val-required');
                                $(this).removeAttr('data-val');
                                $(this).removeAttr('required');
                            }

                        } else {
                            $(this).addClass('valid');
                            $(this).removeAttr('data-val-required');
                            $(this).attr('data-val', false);
                            $(this).removeAttr('required');
                        }
                    }
                    if ($(this).attr('type') === 'number') {
                        let required = $(this).attr('required');
                        if (required != undefined) {
                            $(this).addClass('valid');
                            $(this).removeAttr('data-val-required');
                            $(this).removeAttr('data-val', false);
                        }
                    }
                    // console.log(text);
                    if ($(this).hasClass('select-dropdown')) {
                        return;
                    }
                    let hasrequired = $(this).attr('required');
                    if (hasrequired === 'required') {
                        if (this.nodeName === "SELECT") {
                            let label = $(this).closest('.input-field').find('label').text();
                            $(this).closest('.input-field').find('label').append('<span style="color:red;" class="req-flag"> *</span>');
                        } else {
                            label.append('<span style="color:red;" class="req-flag"> *</span>');
                        }
                        $('.multiple-select-dropdown>li>span>label>span').remove();
                    }

                })
                $(form).removeData('validator');
                $(form).removeData('unobtrusiveValidation');
                $.validator.unobtrusive.parse($(form));
                setTimeout(function () {
                    $(form).removeData('validator');
                    $(form).removeData('unobtrusiveValidation');
                    $.validator.unobtrusive.parse($(form));
                }, 300);

            },
            PostWithOutPutModel: function (path, param) {
                param = JSON.stringify(param);
                $.ajax({
                    type: "Post",
                    url: `${WebSite.config.baseURL}${path}`,
                    data: param,
                    contentType: "application/json; charset=utf-8",
                    dataType: "json",
                    success: function (data) {
                        if (data.success) {
                            WebSite.showmessage(data.message, 1);
                        } else {
                            WebSite.showmessage(data.message, 2);
                        }
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                    }
                });
            },
            Post: function (path, param) {
                param = JSON.stringify(param);
                $.ajax({
                    type: "Post",
                    url: `${WebSite.config.baseURL}${path}`,

                    data: param,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#deletepopupmodel").html(data);
                        $("#deletepopupmodel").addClass('show');
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                    }
                });
            },
            GetAppSettingPartialForm: function (appid) {
                $.ajax({
                    type: "get",
                    url: `/appdatasetting/getappdatasettingbyid?appid=${appid}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#removemsg").remove();
                        $(".addformhere").html(data);
                        WebSite.manageinput();
                    },
                });
            },
            ShowPageByUrl: function (url) {
                $.ajax({
                    type: "get",
                    url: url,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#setpagehere").html(data);
                        WebSite.manageinput();
                    },
                });
            },
            manageinput: function () {
                $(".mdl-textfield__input").each(function () {
                    var inputval = $(this).val();
                    if (inputval == undefined || inputval == "") {
                        $(this).closest('div').removeClass('is-dirty');
                    } else {
                        $(this).closest('div').addClass('is-dirty');
                    }
                    $(this).closest('div').removeClass('is-focused');
                });
            },
            CollectionPost: function (path) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#popupmodel").html(data);
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                    }
                });
            },
            HTMLGet: function (path) {
                //param = JSON.stringify(param);
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,

                    //data: param,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#popupmodel").html(data);
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                    }
                });
            },
            SaveProfilePicture: function (path) {
                var param = JSON.stringify({
                    MediumPhoto: path
                });
                $.ajax({
                    type: "POST",
                    url: `${location.protocol}//${window.location.host}/Profile/SaveProfile`,
                    data: param,
                    contentType: "application/json; charset=utf-8",
                    dataType: "json",
                    beforeSend: function () {
                        WebSite.showmessage("Profile Picture is Loading Please wait...", 1);
                    },
                    success: function (data) {
                        if (data !== null) {
                            $("#myprofilecrop").removeAttr('open');
                            WebSite.showmessage("Profile picture is updated", 1);
                            if ($("#usersmimg").attr('id') == undefined) {
                                window.location.reload();
                            }
                            $("#usersmimg").attr('src', data.smallPhoto);
                            $("#submit").attr('disabled', false);
                        } else {
                            window.location.replace(`${location.protocol}//${window.location.host}/Home/Logout`);
                        }
                    },
                    error: function (xhr) {
                        WebSite.showmessage("There was error uploading files", 2);
                    }
                });
            },
            b64toBlob: function (b64Data, contentType, sliceSize) {
                contentType = contentType || '';
                sliceSize = sliceSize || 512;
                var byteCharacters = atob(b64Data);
                var byteArrays = [];
                for (var offset = 0; offset < byteCharacters.length; offset += sliceSize) {
                    var slice = byteCharacters.slice(offset, offset + sliceSize);
                    var byteNumbers = new Array(slice.length);
                    for (var i = 0; i < slice.length; i++) {
                        byteNumbers[i] = slice.charCodeAt(i);
                    }
                    var byteArray = new Uint8Array(byteNumbers);
                    byteArrays.push(byteArray);
                }
                var blob = new Blob(byteArrays, { type: contentType }, { fileName: "ppp.JPG" });
                return blob;
            },
            MaterialSelect: function () {
                $('select').each(function () {
                    let selectedval = $(this).attr('value');
                    if (selectedval == undefined) {
                        selectedval = $(this).val();
                    }
                    $(this).val(selectedval);
                    $(this).material_select();
                });

            },
            FileUploader: function (fileUpload) {
                $("#submit").attr('disabled', true);
                var fileformat;
                var imageonly = fileUpload.split(';');
                var contenttype = imageonly[0].split(':')[1];
                fileformat = contenttype.split('/')[1];
                var realdata = imageonly[1].split(',')[1];
                var blob = WebSite.b64toBlob(realdata, contenttype);
                var filename = "pic." + fileformat;
                var data = new FormData();
                data.append("UploadLocation", "\\Images\\UserPhoto\\");
                data.append("FileInitials", "userprofile");
                data.append(filename, blob, filename);
                $.ajax({
                    type: "POST",
                    url: `${location.protocol}//${window.location.host}/FileUpload/UploadFilesWihtLocation`,
                    contentType: false,
                    processData: false,
                    data: data,
                    success: function (messege) {
                        messege = messege.toString();
                        WebSite.SaveProfilePicture(messege);
                    }
                });
            },
            ShowCancelPopUp: function (link) {
                console.log(link);
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}/home/cancelpopup`,

                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#deletepopupmodel").html(data);
                        $("#deletepopupmodel").addClass('show');
                        //if (link == 'javascript:void(0)') {
                        //    $("[data-dismiss='modal']").trigger('click');
                        //    return;
                        //}
                        var modal = document.getElementById("deletepopup");
                        var btn = document.getElementsByClassName("deletethis");
                        var span = document.getElementsByClassName("close")[0];

                        btn.onclick = function () {
                            modal.style.display = "block";
                        }
                        window.onclick = function (event) {
                            if (event.target == modal) {
                                modal.style.display = "none";
                            }
                        }
                        $(".cancelpopup").attr('data-reload', link);
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                        console.log(xhr);
                    }
                });
            },
            ShowCancellationConfirm: function () {

                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}/home/ProductCancellationPopUp`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#deletepopupmodel").html(data);
                        $("#deletepopupmodel").addClass('show');
                        var modal = document.getElementById("deletepopup");
                        var btn = document.getElementsByClassName("deletethis");
                        var span = document.getElementsByClassName("close")[0];

                        btn.onclick = function () {
                            modal.style.display = "block";
                        }
                        window.onclick = function (event) {
                            if (event.target == modal) {
                                modal.style.display = "none";
                            }
                        }
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                        console.log(xhr);
                    }
                });
            },
            modelpopup: function (clss) {
                var modal = document.getElementById("deletepopup");
                // Get the button that opens the modal
                var btn = document.getElementsByClassName(clss);
                // Get the <span> element that closes the modal
                var span = document.getElementsByClassName("close")[0];
                // When the user clicks the button, open the modal
                btn.onclick = function () {
                    modal.style.display = "block";
                }

                // When the user clicks on <span> (x), close the modal
                // When the user clicks anywhere outside of the modal, close it
                window.onclick = function (event) {
                    if (event.target == modal) {
                        modal.style.display = "none";
                        $('.modal').removeClass('show');
                    }
                }
            },
            ShowVariant: function (id) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}/products/imageattribute?linkguid=` + id,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#variant_popup").show();
                        $("#variant_popupdetails").html(data);
                    },
                    beforeSend: function () {
                    }, complete: function () {

                    },
                    error: function (xhr) {
                        console.log(xhr);
                    }
                });
            },
            AskForDelete: function (path, cls, attr) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#deletepopupmodel").html(data);
                        $("#deletepopupmodel").addClass('show');
                        WebSite.modelpopup('deletethis');
                    },
                    beforeSend: function () {
                    }, complete: function () {
                        $("#deleteid").addClass(cls);
                        $("#deleteid").attr('data-id', attr);
                        $("#deleteid").attr('data-deleteurl', path);
                    },
                    error: function (xhr) {
                        console.log(xhr);
                    }
                });
            },
            AskForApprove: function (path, cls, attr) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#deletepopupmodel").html(data);
                        $("#deletepopupmodel").addClass('show');
                        WebSite.modelpopup('approvethis');
                        // The approve dialog can include a <select> injected after page load,
                        // which Materialize hides by default until this init runs on it.
                        $('#approveSettingSelect').material_select();
                    },
                    beforeSend: function () {
                    }, complete: function () {
                        $("#approveid").addClass(cls);
                        $("#approveid").attr('data-id', attr);
                        $("#approveid").attr('data-approveurl', path);
                    },
                    error: function (xhr) {
                        console.log(xhr);
                    }
                });
            },
            Presciption: function (path, cls, attr) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#deletepopupmodel").html(data);
                        $("#deletepopupmodel").addClass('show');
                        WebSite.modelpopup('deletethis');
                    },
                    beforeSend: function () {
                    }, complete: function () {
                        $("#deleteid").addClass(cls);
                        $("#deleteid").attr('data-id', attr);
                        $("#deleteid").attr('data-deleteurl', path);
                    },
                    error: function (xhr) {
                        console.log(xhr);
                    }
                });
            },
            ComposeView: function (path) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "json",
                    success: function (data) {

                        if (data == null || data == undefined) {
                            return;
                        }
                        $("#FromName").val(data.fromName);
                        $("#SendTo").val(data.emailID);
                        $("#SendEmail").val(data.sendEmail);
                        WebSite.manageinput();
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                    }
                });
            },
            ShowEmail: function (path, obj) {
                $.ajax({
                    type: "Post",
                    url: `${WebSite.config.baseURL}${path}`,
                    data: JSON.stringify(obj),
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $('#view-dialog').attr('open', 'open');
                        $("#view-dialog").html(data);
                    }
                });
            },
            AskForView: function (path, cls, attr) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $('#view-dialog').attr('open', 'open');
                        $("#view-dialog").html(data);
                    },
                    beforeSend: function () {
                    }, complete: function () {
                        $("#deleteid").addClass(cls);
                        $("#deleteid").attr('data-id', attr);
                    },
                    error: function (xhr) {
                    }
                });
            },
            DeleteNotification: function (notificationseen) {
                $.ajax({
                    type: "post",
                    data: JSON.stringify(notificationseen),
                    url: `${WebSite.config.baseURL}/home/deletenotificationbyid`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "json",
                    success: function (data) {
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                    }
                });
            },
            AjaxPostOnly: function (data, url) {
                console.log(JSON.stringify(data));

                $.ajax({
                    type: "post",
                    data: JSON.stringify(data),
                    url: `${WebSite.config.baseURL}${url}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "json",
                    success: function (data) {
                        if (data == 1) {
                            window.location.reload();
                        }
                    },
                    beforeSend: function () {
                    }, complete: function () {
                    },
                    error: function (xhr) {
                    }
                });
            },
            showmessage: function (message, msgtype) {

                var msgclass = "alert-danger";
                if (msgtype == 1) {
                    msgclass = "alert-success";
                }
                var alertmessage = `'<div class="alert ${msgclass} alert-dismissible text-center" style="text-align:center; font-size:17px;" role="alert">`;
                alertmessage += `<span class="closebtn" onclick="this.parentElement.style.display='none';">&times;</span>`;
                alertmessage += message + '</div>';
                $("#mastermsg").html(alertmessage);
                setTimeout(function () {
                    $('#mastermsg').html('');
                }, 10000);
            },
            LoadPartialView: function (path, appendid, appendclass) {
                $.ajax({
                    type: "Get",
                    url: `${WebSite.config.baseURL}${path}`,
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        if (appendid != undefined) {
                            $("#" + appendid).html(data);
                            $(appendid + ',.input-field').each(function () {
                                $(this).find('label').addClass('active');
                            });
                            $('select').material_select();
                        } else if (appendclass != undefined) {
                            $("." + appendid).html(data);
                            $(appendclass + ',.input-field').each(function () {
                                $(this).find('label').addClass('active');
                            });
                            $('select').material_select();
                        }
                    },
                    beforeSend: function () {
                    }, complete: function () {

                    },
                    error: function (xhr) {
                    }
                });
            },
            ActiveField: function () {
                $('.input-field').each(function () {
                    let type = $(this).find('input').attr('type');
                    if (type !== 'checkbox' && type !== 'radio') {
                        $(this).find('label').addClass('active');
                    }
                });
            },
            CleanField: function (formid) {
                $(formid).each(function () {
                    $(this).find('input').val('');
                    $(this).find('select').val('');

                });
            },
            showLoader: function () {
                $("#site_Loader").removeClass("hide");
            },
            hideLoader: function () {
                $("#site_Loader").addClass("hide");
            },
            SendComposeMail: function (objdata) {
                $.ajax({
                    type: "Post",
                    url: `${WebSite.config.baseURL}/email/sendcomposemail`,
                    data: JSON.stringify(objdata),
                    contentType: "application/json; charset=utf-8",
                    dataType: "json",
                    success: function (data) {
                        if (data.success) {
                            WebSite.showmessage(data.message, 1);
                            $("#FromName").val("");
                            $("#SendTo").val("");
                            $("#SendEmail").val("");
                            $("#Subject").val("");
                            CKEDITOR.instances.mailcontent.setData('');
                            $("#attachment").val("");
                        } else {
                            WebSite.showmessage(data.message, 0);
                        }
                        $(".closebutton").click();
                    },
                });
            },
            AjaxFunctionWithLoad: function (method, postdata, url, appendid, isreload) {

                WebSite.showLoader();
                $.ajax({
                    type: method,
                    url: url,
                    data: JSON.stringify(postdata),
                    contentType: "application/json; charset=utf-8",
                    dataType: "html",
                    success: function (data) {
                        $("#listclient").html('');
                        $("#addclient").html('');
                        $(appendid).html(data);
                        if (appendid === "#addclient") {
                            let dataval = $('#CCountryID').attr('data-val');
                            $('#CCountryID').val(dataval);
                        }
                        $("select").material_select();
                    },
                    beforeSend: function () {
                        WebSite.showLoader();
                    }, complete: function () {
                        WebSite.hideLoader();
                        let id = $(this).closest('form').attr('id');
                        WebSite.setForm("#" + id);

                        if (appendid === "#leadtraveller") {
                            $("#client_search").css('display', 'none');
                            $("#listclient").html('');
                            $("select").material_select();
                        } else if (appendid === "#addclient") {
                            if (method === "post") {
                                $("#client_search").css('display', 'none');
                                WebSite.showLoader();
                                window.location.reload();
                            }
                            $("select").material_select();
                        }
                        else if (isreload) {
                            WebSite.showLoader();
                            window.location.reload();
                            $("#client_search").css('display', 'none');
                        }
                    },
                    error: function (xhr) {

                    }

                });
            },
            AjaxFunctionForSearchList: function (method, postdata, url, appendid, isreload) {
                WebSite.showLoader();
                $.ajax({
                    type: method,
                    url: url,
                    data: JSON.stringify(postdata),
                    contentType: "application/json; charset=utf-8",
                    dataType: "json",
                    success: function (data) {
                        let searchdiv = '<ul class="search_flight"><li><a>Not Found</a></li></ul>';
                        if (data != undefined) {
                            searchdiv = '<ul class="search_flight">';
                            for (var i = 0; i < data.length; i++) {
                                searchdiv += `<li class='select_product_on_search' data-link='/product/${data[i].productGUID}/${data[i].stringValue}'><a>${data[i].productName}</a></li>`
                            }
                            searchdiv += '</ul>';
                        }
                        $(appendid).html(searchdiv);
                    },
                    beforeSend: function () {
                        let searchdiv = '<ul class="search_flight"><li><a>Seaching...<a></li></ul>';
                        $(appendid).html(searchdiv);
                    }, complete: function () {
                        //;
                        //WebSite.hideLoader();
                        //let id = $(this).closest('form').attr('id');
                        //WebSite.setForm("#" + id);

                        //if (appendid === "#passengerlist") {

                        //        $("#client_search").css('display', '');
                        //        WebSite.showLoader();
                        //        window.location.reload();                           
                        //    $("select").material_select();                        }
                        //else if (isreload) {
                        //    WebSite.showLoader();
                        //    window.location.reload();
                        //    $("#passengerlist_search").css('display', 'none');
                        //}
                    },
                    error: function (xhr) {

                    }

                });
            },

            init: function () {

                var pdivid;
                var ids = [];
                var names = [];
                var vals = [];
                var Description = [];
                var menuid;

                $(document).ready(function () {

                    $("#importclientbtn").click(function () {

                        $("#importclient").addClass('show');
                        WebSite.modelpopup('deletethis');
                    })
                    $("#btn-advance-search").click(function () {
                        $(".advance_section_added").toggle();
                    });

                    $("#sendemail").click(function (e) {
                        WebSite.showLoader();
                        var param = {};
                        var documentDataTypes = [];
                        param.BookingRef = $("#bookingref").val();
                        param.BookingRef = parseInt(param.BookingRef);
                        param.EmailTo = $("#emailaddress").val();
                        var emailReg = /^([\w-\.]+@([\w-]+\.)+[\w-]{2,4})?$/;
                        var isCorrect = emailReg.test(param.EmailTo);
                        if (!isCorrect) {
                            alert('please enter valid email address');
                            return;
                        }
                        param.EmailType = $("#emailtype").val();
                        param.EmailType = parseInt(param.EmailType);
                        param.ShowCompanyLogo = $('#companylogo').prop('checked');
                        param.PrintCompanyAddress = $('#printcompany').prop('checked');
                        $('.tr-document').each(function () {
                            documentType = {};
                            let checked = $(this).find(".checkbox_wrapper").find('input').prop('checked');
                            if (checked) {
                                documentType.Type = $(this).find('#document-action').attr("data-fileType");
                                documentType.HotelGuid = $(this).find('#document-action').attr("data-hotelname");
                                documentType.ProductGuid = $(this).find('#document-action').attr("data-productguid");
                                documentType.Value = "d";
                                documentDataTypes.push(documentType);
                            }
                        });

                        param.EmailAttachment = documentDataTypes;
                        if (param.EmailAttachment.length == 0) {
                            alert('select atleast one document');

                        }
                        WebSite.showLoader();
                        $.ajax({
                            type: "Post",
                            url: `/bookingqueue/sendemail`,
                            data: JSON.stringify(param),
                            contentType: "application/json; charset=utf-8",
                            dataType: "html",
                            success: function (data) {
                                WebSite.showLoader();
                                $("#emailModel").hide();
                                window.location.reload();
                            },
                            beforeSend: function () {
                                WebSite.showLoader();

                            }, complete: function () {
                                WebSite.showLoader();
                            },
                            error: function (xhr) {
                                WebSite.showLoader();
                                window.location.reload();
                            }
                        });

                    })
                    $(document).ajaxComplete(function () {
                        setTimeout(function () {
                            WebSite.hideLoader();
                            $('form').each(function () {
                                let id = $(this).attr('id');
                                WebSite.setForm("#" + id);
                                $("form").submit(function (e) {
                                    var id = $(this).attr('id');
                                    WebSite.showLoader();
                                    if (id === undefined) {
                                        let numbar = Math.random();
                                        numbar = numbar.toString().replace('0.', 'Form-id-');
                                        id = numbar;
                                        $(this).attr('id', id);
                                    }
                                    $('.req-flag').remove();
                                    WebSite.ActiveField();
                                    $('.select-dropdown-error').removeClass('select-dropdown-error');
                                    $('.field-validation-error').remove();
                                    WebSite.parseAttr("#" + id, e, languagemodel);
                                });

                            });

                        }, 300);
                    });

                    $.ajaxSetup({
                        beforeSend: function (xhr, settings) {
                            WebSite.showLoader();
                        }
                    });
                    $(".predepaturecheck").click(function () {
                        let param = {};
                        param.BookingRef = parseInt($(this).attr('data-bookingref'));
                        if ($(this).prop("checked") == true) {
                            param.IsCheckedPredepature = true;
                            $(this).closest('tr').removeClass("predepature-red");
                            $(this).closest('tr').addClass("predepature-green");

                        }
                        else if ($(this).prop("checked") == false) {
                            param.IsCheckedPredepature = false;
                            $(this).closest('tr').addClass("predepature-red");
                            $(this).closest('tr').removeClass("predepature-green");
                        }
                        WebSite.AjaxPostOnly(param, '/bookingqueue/predepaturecheck');
                    });
                    $(".IsCheckQuality").click(function () {
                        let param = {};
                        param.BookingRef = parseInt($(this).attr('data-bookingref'));
                        if ($(this).prop("checked") == true) {
                            param.IsCheckQuality = true;
                            $(this).closest('tr').removeClass("predepature-red");
                            $(this).closest('tr').addClass("predepature-green");
                        }
                        else if ($(this).prop("checked") == false) {
                            param.IsCheckQuality = false;
                            $(this).closest('tr').addClass("predepature-red");
                            $(this).closest('tr').removeClass("predepature-green");
                        }
                        WebSite.AjaxPostOnly(param, '/bookingqueue/bookingdetailscheckquality');
                    });


                    $('.mainclickdiv').click(function () {
                        var divid = $(this).attr('id');
                        var getidfromcls = $("." + divid).attr("id");
                        console.log(getidfromcls);
                        $(".collapse").removeClass('show');
                        if (pdivid != divid) {
                            pdivid = divid;
                            $("." + divid).addClass('show');
                            $("." + divid).removeClass('hide');
                        } else {
                            pdivid = "";
                            $("." + divid).addClass('hide');
                            $("." + divid).removeClass('show');
                        }
                    });
                    $("[data-menuid]").click(function () {
                        let id = $(this).data('menuid');
                        window.localStorage.setItem('activemenu', id);
                    });
                });

                //$(document).on('click', '#receiptcancel', function () {
                //    $('#receiptsection').hide();
                //    $('.btn_listing_holder').show();
                //    $('.receipthistrory').show();
                //    $('.receiptlist').show();
                //    setTimeout(function () {
                //        $('#deletepopupmodel').removeClass('show');
                //    }, 100)

                //});
                $(document).on('click', '.select_product_on_search', function () {
                    
                    let link = $(this).attr('data-link');
                    let text = $(this).find('a').text();
                    $(this).closest('div').closest('.product_link').find('.link_input').val(link);
                    $(this).closest('div').closest('.product_link').find('.linkName_input').val(text);
                });

                $(document).on('keypress', '.product_search', function () {
                    let search = $(this).val();
                    if (search.length > 3) {
                        let common = {
                            StringValue: search
                        };
                        let divid = "#" + $(this).closest('div').find('.search_div_product_ul').attr('id');
                        WebSite.AjaxFunctionForSearchList('post', common, '/products/productdrop', divid, false);
                    }

                });
                $(document).on('click', '.subagent-select', function () {
                    let userid = $(this).attr('data-userid');
                    let name = $(this).html();
                    $("#subagent-input-val").val(name);
                    $(".subagent-input-guid").val(userid);
                    $("#subagentlist").html("");
                });
                $(document).on('keyup', '.GetSubAgentDropDown', function () {
                    let val = $(this).val();
                    if (val.length <= 3) {
                        $(".search_dropdown_container").html("<div class=\"search_dropdown\"> Searching... </div >");
                        return;
                    }
                    var param = {
                        CommonString: val
                    }
                    param = JSON.stringify(param);
                    $.ajax({
                        type: "POST",
                        data: param,
                        url: `/subagent/GetSubAgentDropDownSearch`,
                        contentType: "application/json; charset=utf-8",
                        dataType: "html",
                        success: function (data) {
                            $(".search_dropdown_container").html(data);
                            $(".search_dropdown_container").show();
                        },
                        beforeSend: function () {
                            //$("#search_field-subagent").find('#subagentlist').remove();
                            //let li = `<li class="dropdown-li">Searching...</li>`;
                            //$("#search_field-subagent").append(`<ul id="subagentlist" class="drop-down-custome">` + li + `</ul>`);
                        }, complete: function () {

                        },
                        error: function (xhr) {
                            console.log(xhr)
                        }
                    })
                });

                //$(".clickable_search_dropdown").on("click", function () {
                //    
                //    var SubagentGUID = this.getAttribute("id");
                //    $.ajax({
                //        type: "Get",
                //        data: SubagentGUID,
                //        url: `/subagent/GetSubAgentFinancialDetail`,
                //        contentType: "application/json; charset=utf-8",
                //        dataType: "html",
                //        success: function (data) {
                //            $("#subagent_financial_deatil").html(data);
                //        },
                //        beforeSend: function () {

                //        }, complete: function () {
                //            
                //        },
                //        error: function (xhr) {
                //            console.log(xhr)
                //        }
                //    })
                //});


               
               
                function setcookies(lng) {
                    $.ajax({
                        type: "Get",
                        url: `${WebSite.config.baseURL}/home/setcookies?lng=${lng}`,
                        contentType: "application/json; charset=utf-8",
                        dataType: "json",
                        success: function (data) {
                            window.localStorage.removeItem("languagemodel");
                        }, complete: function (data) {
                            window.localStorage.removeItem("languagemodel");
                        }
                    });

                }
                $("#language-select").change(function () {
                    let lang = $(this).val();
                    let path = window.location.pathname;
                    let search = window.location.search;
                    setcookies(lang);
                    if (search != "") {
                        search = search.split('&');
                        let parameter = "";
                        for (var i = 0; i < search.length; i++) {
                            if (!search[i].includes('ln')) {
                                parameter = parameter + search[i] + "&";
                            }
                        }
                        path = path + parameter;
                        if (parameter == "") {
                            window.location.href = path + "?ln=" + lang;
                            return;
                        }
                        window.location.href = path + "ln=" + lang;
                    } else {
                        window.location.href = path + "?ln=" + lang;
                    }

                });
                function checkDuplicate() {
                    var allgood = true;
                    for (var i = 0; i <= ids.length; i++) {
                        for (var j = i; j <= ids.length; j++) {
                            if (i != j && ids[i] == ids[j]) {
                                allgood = false;
                                $('ol.simple_with_drop li#dropcheck_' + ids[i]).css({ "background-color": "#46800045" });
                                WebSite.showmessage("This Section is Already Exists!!!", 2);
                            }
                        }
                    }
                    return allgood;
                }
                $(document).on('click', '[data-dismiss]', function () {
                    $(this).closest('.show').css('display', 'none');
                    $(this).closest('.show').removeClass('show');

                });
              
                $(document).on('click', '#IsLead', function () {
                    let ischecked = $("#IsLead").prop('checked');
                    $("#IsLead").val(ischecked);
                })
             
                // $(document).on("submit", "form", function (e) {
                //$("#manualflightadd").submit(function (e) {
                //    e.preventDefault();
                //    console.log(this);
                //});
             

                //AddHotel
                $(document).on('click', '#add_button_hotel', function () {
                    $("#add_hoteldetail").css('display', '');
                    $("select").material_select();

                });
                $(document).on('click', '#addhotel_cancel', function () {
                    $("#add_hoteldetail").css('display', 'none');

                })
                $(document).on('click', '#AddHotelData', function (e) {
                    let returndata;
                    let id = $(this).closest('form').attr('id');
                    let languagemodel = window.localStorage.getItem('languagemodel');
                    if (languagemodel !== undefined && languagemodel !== "" && languagemodel !== null) {
                        languagemodel = JSON.parse(languagemodel);
                        returndata = WebSite.parseAttr("#" + id, e, languagemodel);
                    }

                    if (returndata) {
                        let flightBookDetailsGUID = $("#FlightBookDetailsGUID").val();
                        let hotelname = $("#HHotel_Name").val();
                        let starrating = $("#HStarRating").val();
                        let doornumbername = $("#HDoorNumberName").val();
                        let street = $("#HStreet").val();
                        let city = $("#Hotel_City").val();
                        let postalcode = $("#HPostalCode").val();
                        let countrycode = $("#HCountryCode").val();
                        let telephone = $("#HTelePhone").val();
                        let emailid = $("#HEmailID").val();

                        let objHotelDetailInfo = {
                            FlightBookDetailsGUID: flightBookDetailsGUID,
                            HotelName: hotelname,
                            StarRating: starrating,
                            DoorNumberName: doornumbername,
                            Street: street,
                            City: city,
                            PostalCode: postalcode,
                            CountryCode: countrycode,
                            TelePhone: telephone,
                            EmailID: emailid,

                        }

                        WebSite.AjaxFunctionForAddHotel('post', objHotelDetailInfo, '/hotel/AddHotelDetail', "#addhoteldetail", true);
                    }
                });
                //edithotelmanually
                $(document).on('click', '.Edit_Hotel', function (e) {
                    let dataurl = $(this).attr('data-url');

                    WebSite.AjaxFunctionForAddHotel('get', null, dataurl, "#edithoteldetail", true);
                    //$("#hotel_manual").css('display', '');
                    //$('.itinerary_block').css('display', 'none');

                });


                $(document).on('click', '#CancelHotelmanually', function () {
                    $("#hotel_manual").css('display', 'none');
                    $('.itinerary_block').show();
                    $('.itinerary_block').css('display', '');

                })
                $(document).on('click', '#AddHotelManually', function (e) {
                    WebSite.showLoader();
                    let returndata;
                    let id = $(this).closest('form').attr('id');
                    let languagemodel = window.localStorage.getItem('languagemodel');
                    if (languagemodel !== undefined && languagemodel !== "" && languagemodel !== null) {
                        languagemodel = JSON.parse(languagemodel);
                        returndata = WebSite.parseAttr("#" + id, e, languagemodel);
                    }
                    if (returndata) {
                        let flightBookingGUID = '';
                        let itineraryGUID = '';
                        let roomType = '';
                        let meal = '';
                        let adultcount = 0;
                        let childcount = 0;
                        let infantcount = 0;
                        let RoomInfoList = new Array();
                        let i = 0;


                        let hotelGUID = $('#HHotelGUID').val()
                        let hotelName = $('#HHotelName').val();
                        let checkInDate = $('#HCheckInDate').val();
                        let checkInTime = $('#HCheckInTime').val();
                        let checkOutDate = $('#HCheckOutDate').val();
                        let checkOutTime = $('#HCheckOutTime').val();
                        let citycode = $('#HCity').val();
                        let hSupplier = $('#HSupplierGUID').val();
                        let supplierRefNumber = $('#HSupplierRefNumber').val();
                        let hSupplierDueDate = $('#HSupplierDueDate').val();
                        let hCancellationDate = $('#HCancellationDate').val();

                        let hotelDescription = $('#HotelDescription').val()
                        let otherNotes = $('#OtherNotes').val()
                        let noteToPrint = $('#NoteToPrint').val()
                        let bookingRef = parseInt($('#bookingref').val());

                        $('.hotelsegmentcount').each(function () {
                            itineraryGUID = $('#HItineraryGUID_' + i).val()

                            if (itineraryGUID == "") {
                                itineraryGUID = '00000000-0000-0000-0000-000000000000';
                            }

                            roomType = $('#HRoomType_' + i).val();
                            meal = $('#HMeal_' + i).val();
                            let adtcount = $('#HAdultCount_' + i).val()
                            if (Number.isNaN(adtcount) || adtcount == undefined || adtcount === "") {
                                adultcount = 0
                            } else {
                                adultcount = parseInt(adtcount);
                            }
                            let chdcount = $('#HChildCount_' + i).val()
                            if (Number.isNaN(chdcount) || chdcount == undefined || chdcount === "") {
                                childcount = 0
                            } else {
                                childcount = parseInt(chdcount);
                            }
                            let infcount = $('#HInfantCount_' + i).val()
                            if (Number.isNaN(infcount) || infcount == undefined || infcount === "") {
                                infantcount = 0
                            } else {
                                infantcount = parseInt(infcount);
                            }

                            let RoomInfoLists = {
                                ItineraryGUID: itineraryGUID,
                                AdultCount: adultcount,
                                ChildCount: childcount,
                                InfantCount: infantcount,
                                RoomType: roomType,
                                Meal: meal,

                            }

                            RoomInfoList.push(RoomInfoLists);
                            i++;
                        })
                        flightBookingGUID = '';
                        flightBookingGUID = $('#HFlightBookDetailsGUID').val();
                        if (flightBookingGUID == "") {
                            flightBookingGUID = '00000000-0000-0000-0000-000000000000';
                        }

                        let HotelManualInfo = {
                            FlightBookDetailsGUID: flightBookingGUID,
                            RoomInfoList: RoomInfoList,
                            HotelGUID: hotelGUID,
                            HotelName: hotelName,
                            CheckInDate: checkInDate,
                            CheckInTime: checkInTime,
                            CheckOutDate: checkOutDate,
                            CheckOutTime: checkOutTime,
                            CityCode: citycode,
                            SupplierGUID: hSupplier,
                            SupplierRefNumber: supplierRefNumber,
                            SupplierPaymentDueDate: hSupplierDueDate,
                            CancellationDate: hCancellationDate,
                            OtherNotes: otherNotes,
                            HotelDescription: hotelDescription,
                            NoteToPrint: noteToPrint,
                            BookingRef: bookingRef
                        }
                        WebSite.AjaxPostOnly(HotelManualInfo, '/hotel/AddHotelManually');
                    }


                });
                //AddCar
                $(document).on('click', '#add_button_car', function () {
                    $("#add_cardetail").css('display', '');
                    $("select").material_select();

                });
                $(document).on('click', '#addcar_cancel', function () {
                    $("#add_cardetail").css('display', 'none');

                });
                $(document).on('click', '#AddCarData', function (e) {
                    let returndata;
                    let id = $(this).closest('form').attr('id');
                    let languagemodel = window.localStorage.getItem('languagemodel');
                    if (languagemodel !== undefined && languagemodel !== "" && languagemodel !== null) {
                        languagemodel = JSON.parse(languagemodel);
                        returndata = WebSite.parseAttr("#" + id, e, languagemodel);
                    }

                    if (returndata) {
                        let flightBookDetailsGUID = $("#FlightBookDetailsGUID").val();
                        let carname = $("#CCar_Name").val();
                        let carmodel = $("#CCarModel").val();
                        let aircondition = $("#CAirCondition").val();
                        let transmissiontype = $("#CTransmissionType").val();
                        let cartype = $("#CCar_Type").val();


                        let objCarDetailInfo = {
                            FlightBookDetailsGUID: flightBookDetailsGUID,
                            CarName: carname,
                            CarModel: carmodel,
                            AirCondition: aircondition,
                            TransmissionType: transmissiontype,
                            CarType: cartype
                        }

                        WebSite.AjaxFunctionForAddHotel('post', objCarDetailInfo, '/car/AddcarDetail', "#addcardetail", true);
                    }
                });
                //edit car
                $(document).on('click', '.Edit_Car', function (e) {
                    let dataurl = $(this).attr('data-url');
                    WebSite.AjaxFunctionForAddHotel('get', null, dataurl, "#editcardetail", true);

                });
                $(document).on('click', '#CancelCarmanually', function () {
                    $("#car_manual").css('display', 'none');
                    $('.itinerary_block').css('display', '');
                    $('.cleanCarManually').each(function () {
                        $(this).find('input').val('');
                        $(this).find('select').val('00000000-0000-0000-0000-000000000000');
                        $(this).find('.carnameview').html('');
                    });
                    $('#CFlightBookDetailsGUID').val('00000000-0000-0000-0000-000000000000')
                    $('#CProductBookDetailsGUID').val('00000000-0000-0000-0000-000000000000')
                    $('.cleantextarea').each(function () {
                        $(this).find('textarea').html('');
                        $(this).find('textarea').val('');
                    });
                    $('#CSupplierGUID').material_select()
                })
                // Transfer 

                //edit transfer
                $(document).on('click', '.Edit_Transfer', function (e) {
                    let dataurl = $(this).attr('data-url');
                    WebSite.AjaxFunctionForAddHotel('get', null, dataurl, "#edittransferdetail", true);

                });
                $(document).on('click', '#CancelTransfermanually', function () {
                    $("#transfer_manual").css('display', 'none');
                    $('.itinerary_block').css('display', '');
                    $('.cleanTransferManually').each(function () {
                        $(this).find('input').val('');
                        $(this).find('select').val('00000000-0000-0000-0000-000000000000');

                    });
                    $('#TFlightBookDetailsGUID').val('00000000-0000-0000-0000-000000000000')
                    $('#TProductBookDetailsGUID').val('00000000-0000-0000-0000-000000000000')
                    $('.cleantextarea').each(function () {
                        $(this).find('textarea').html('');
                        $(this).find('textarea').val('');
                    });
                    $('#TSupplierGUID').material_select()
                })

                //Tour/Package
                //edit tour
                $(document).on('click', '.Edit_Tour', function (e) {
                    let dataurl = $(this).attr('data-url');
                    WebSite.AjaxFunctionForAddHotel('get', null, dataurl, "#edittourdetail", true);

                });
                $(document).on('click', '#CancelTourmanually', function () {
                    $("#tour_manual").css('display', 'none');
                    $('.itinerary_block').css('display', '');
                    $('.cleanTourManually').each(function () {
                        $(this).find('input').val('');
                        $(this).find('select').val('00000000-0000-0000-0000-000000000000');
                        $('.pdatesview').html('');
                        $('.descriptionClean').html('');
                        $('.descriptionClean').val('');
                    });
                    $('#PFlightBookDetailsGUID').val('00000000-0000-0000-0000-000000000000')
                    $('#PProductBookDetailsGUID').val('00000000-0000-0000-0000-000000000000')
                    $('.cleantextarea').each(function () {
                        $(this).find('textarea').html('');
                        $(this).find('textarea').val('');
                    });

                    $('#PSupplierGUID').material_select()
                })

                window.onbeforeunload = function () {
                    WebSite.showLoader();
                    setTimeout(function () {
                        WebSite.showLoader();
                    }, 200);
                }
                $(document).on('click', '#select-search-for-flight-clients', function () {
                    let clienturl = $(this).attr('data-client-url');
                    let datadivid = $(this).attr('data-divid');
                    let datashowid = $(this).attr('data-showid');

                    let isreload = $(this).attr('data-isreload');
                    if (isreload == undefined) {
                        isreload = false;
                    }
                    $('#search_cancel_client').attr('data-url', clienturl);
                    $('#search_cancel_client').attr('data-showid', datashowid);
                    $('#search_cancel_client').attr('data-id', datadivid);
                    $('#search_cancel_client').attr('data-isreload', isreload);
                    $("#client_search").removeAttr('style');
                    if (datashowid === 'bookingcart') {
                        $('#add_button_client').removeClass('hide');
                    }
                });

                $(document).on('click', '#search_cancel_client', function () {
                    $("#client_search").css('display', 'none');
                    $("#listclient").html('');
                    $("#addclient").html('');
                })
               
                //Passengerlist
                $(document).on('click', '#search_cancel_passenger', function () {
                    $("#passengerlist_search").css('display', 'none');
                    $("#passengerlist").html('');
                    $("#PassengerSearch").val('');

                })
                $(document).on('click', '#passenger_search_btn', function () {
                    $("#PassengerSearch").val('');
                    $("#passengerlist_search").removeAttr('style');
                    $("#passengerlist").html('');

                })

                $(document).on("click", '.passenger_search_button', function () {
                    let passengersearch = $('#PassengerSearch').val();
                    let searchtype = $('#PassengerType').val();

                    let objCommonParameter = {
                        CommonString: passengersearch,
                        CommonString1: searchtype
                    }
                    WebSite.AjaxFunctionForPassengerList('post', objCommonParameter, '/bookingqueue/passengersearchlist', "#passengerlist");
                });

                //$(document).on('click', '.btn-danger', function (e) {
                //    e.preventDefault();
                //    let link = $(this).attr('href');
                //    WebSite.ShowCancelPopUp(link)
                //});
                //$(document).on('click', '.cancelconfirm', function (e) {
                //    e.preventDefault();
                //    WebSite.ShowCancellationConfirm()
                //});
                $(document).on('click', '.packageclone', function () {
                    let packageurl = $(this).data('packageclone');
                    WebSite.LoadPartialView(packageurl, "deletepopupmodel");
                    WebSite.modelpopup('deletethis');
                    $("#deletepopupmodel").addClass("show");
                    $("#deletepopupmodel").removeAttr("style");
                })

                $(document).on('click', '.editprescription', function () {
                    let id = $(this).attr('data-id');
                    let path = "/orders/getprescriptiondetails?ProductOrderItemID=" + id;
                    $.ajax({
                        type: "Get",
                        url: path,
                        contentType: "application/json; charset=utf-8",
                        dataType: "html",
                        success: function (data) {
                            $("#presectionbody").html(data);
                            $(".presectionbody").removeClass('hide');
                            $(".presectionbody").addClass('show');
                            $("select").material_select();
                            WebSite.ActiveField();
                        },
                        beforeSend: function () {
                            WebSite.showLoader();

                        }, complete: function () {
                            WebSite.showLoader();
                        },
                        error: function (xhr) {
                            WebSite.showLoader();
                        }
                    });
                })



                $(document).on('click', '.editmenuthis', function () {
                    let menuid = $(this).data('menuid');
                    WebSite.LoadPartialView(`/admin/GetMenuByID?menuid=${menuid}`, "menuAddSection");
                })
                // WebSite Menu
                $(document).on('click', '.editwebsitemenuthis', function () {
                    let menuid = $(this).attr('data-MenuID');
                    WebSite.LoadPartialView(`/clientsitemenu/getsitemenuid?menuguid=${menuid}`, "websitemenuAddSection");
                });
                $("#updatepnr").click(function () {
                    let url = $(this).attr('data-url');
                    $.ajax({
                        type: "Get",
                        url: url,
                        contentType: "application/json; charset=utf-8",
                        dataType: "html",
                        success: function (data) {
                            $("#updatepnrviews").html(data);
                            $("#pnrbookingref").val($("#bookingref").val())
                            $("select").material_select();
                        },
                        beforeSend: function () {
                        }, complete: function () {
                        },
                        error: function (xhr) {
                        }
                    });
                });
                $(document).on('click', '.importpnr_manaul_update', function () {
                    let url = $(this).attr('data-url');
                    let flightbookdetailsguid = $(this).attr('data-FlightBookDetailsGUID');
                    $.ajax({
                        type: "Get",
                        url: url,
                        contentType: "application/json; charset=utf-8",
                        dataType: "html",
                        success: function (data) {
                            $("#updatepnrviews").html(data);
                            $("#pnrbookingref").val($("#bookingref").val());
                            $("#flightbookdetailsguid").val(flightbookdetailsguid);
                            $("select").material_select();
                        },
                        beforeSend: function () {
                        }, complete: function () {
                        },
                        error: function (xhr) {
                        }
                    });
                });
                $(document).on('change', '.airlinegds_dropdown', function () {

                    let gdsname = $(".airlinegds_dropdown option:selected").text();
                    if (gdsname == "Galelio") {
                        $(this).closest('form').attr('action', '/bookingqueue/importpnr');
                        $("#pnr_only_input").removeClass("hide");
                        $("#PNRNumber").attr("required", "required");
                        $("#manualentry_pnr_div").addClass("hide");
                    } else {
                        $(this).closest('form').attr('action', '/bookingqueue/manualimportpnr');
                        $("#pnr_only_input").addClass("hide");
                        $("#PNRNumber").removeAttr("required");
                        $("#manualentry_pnr_div").removeClass("hide");
                    }
                });
                var languagemodel = {};
                $(document).ready(function () {
                    let bookingpath = window.location.search;
                    if (bookingpath.includes("flight=sf")) {
                        $(`[data-id="billing_tab_3"]`).click();
                        $(".EditManualAir").click();
                    }

                    $(".unchecked").prop("checked", false);
                    let accordion = 0;
                    $(".back-previous").attr('href', document.referrer);
                    $("form").attr('autocomplete', 'off');
                    setTimeout(function () {
                        WebSite.hideLoader();
                    }, 500);

                    $(".accordion").each(function () {
                        if (accordion == 0) {
                            accordion = 1;
                            let panel = this.nextElementSibling;
                            panel.style.display = "block";
                            return;
                        }
                    });
                    mangesideMenu(false);
                    var Body = $('body');
                    Body.addClass('preloader-site');
                    $("#notificationview").load('/home/getnotification');
                    var path = window.location.pathname;
                    var hrf = '';
                    var links = window.document.getElementsByClassName('mdl-navigation__link');
                    var opensection = 0;
                    $(links).each(function () {
                        hrf = $(this).attr('href');
                        if (hrf != undefined && path.toLowerCase() == hrf.toLowerCase()) {
                            $(this).addClass("mdl-navigation__link--current");
                            var maindiv = $(this).closest('.sub-navigation');
                            maindiv.addClass('sub-navigation--show');
                            maindiv.first('a').find("i").closest('a').addClass('mdl-navigation__link--current');
                            window.sessionStorage.setItem('openmenu', hrf);
                            return false;
                        } else {
                            opensection++;
                            if (links.length == opensection) {
                                openSection();
                            }
                        }
                    });
                    let menus = window.localStorage.getItem("menuopen");
                    menuopen = JSON.parse(menus);
                    if (menuopen != null) {
                        for (var i = 0; i < menuopen.length; i++) {
                            $("#" + menuopen[i]).parent().find('.collapsible-body').removeClass('hide');
                            $("#" + menuopen[i]).parent().find('.collapsible-body').addClass('show');
                        }
                    }

                    function openSection() {
                        var openmenu = window.sessionStorage.getItem("openmenu");
                        if (openmenu != null) {
                            $(links).each(function (item) {
                                hrf = $(this).attr('href');
                                if (hrf != undefined && openmenu.toLowerCase() == hrf.toLowerCase()) {
                                    $(this).addClass("mdl-navigation__link--current");
                                    var maindiv = $(this).closest('.sub-navigation');
                                    maindiv.addClass('sub-navigation--show');
                                    maindiv.first('a').find("i").closest('a').addClass('mdl-navigation__link--current');
                                    return false;
                                }
                            });
                        }
                    }
                    //view document files
                    WebSite.manageinput();
                    $("#showofferletter").click(function () {
                        $(".showfiles").removeClass("hidden");
                    });
                    $('input[name=HaveCondition]').change(function () {
                        if ($(this).is(':checked')) {
                            $(".haveconditiondetails").removeClass('hide');
                        } else {
                            $(".haveconditiondetails").addClass('hide');
                        }
                    });
                    $('input[name=IsEducationLoan]').change(function () {
                        if ($(this).is(':checked')) {
                            $(".LoanSanctionLetter").removeClass('hide');
                        } else {
                            $(".LoanSanctionLetter").addClass('hide');
                        }
                    });
                    $('input[name=Married]').change(function () {
                        if ($(this).is(':checked')) {
                            $(".MarriageCertificate").removeClass('hide');
                        } else {
                            $(".MarriageCertificate").addClass('hide');
                        }
                    });
                    //var dateToday = new Date();
                    //$('.globledatetime').datepicker({
                    //    format: "yyyy-mm-dd",
                    //    useCurrent: true,
                    //    todayHighlight: true
                    //});
                    $(document).on("blur", ".datechange", function () {
                        var data = $(this).val();
                        if (data != undefined) {
                            $("#InDate").closest('div').addClass('is-dirty');
                            $("#InDate").closest('div').removeClass('is-invalid');
                        }
                    });
                    //datein visitor

                    $(document).on("blur", ".datechange", function () {
                        var data = $(this).val();
                        if (data != undefined) {
                            $(this).closest('div').addClass('is-dirty');
                            $(this).closest('div').removeClass('is-invalid');
                        }
                    });
                    $("#customallCheck").click(function () {
                        if ($("#customallCheck").is(":checked") == true) {
                            $(".checkchild").prop("checked", true);
                        } else {
                            $(".checkchild").prop("checked", false);
                        }
                    });

                    $('.selectCurrency').each(function () {
                        let currency = $(this).val();
                        if (currency == null || currency == 0 || currency == "") {
                            let defaultCurr = $(".baseCurrencyDefault").val();
                            $(this).find('input').val(defaultCurr);
                            $(this).val(defaultCurr);
                        }

                    });
                    $(".sub_nav_toggle").click(function () {
                        let sub_list = $(this).parent().hasClass('sub_list_active');
                        if (sub_list) {
                            $(this).parent().removeClass('sub_list_active');
                        } else {
                            $(this).parent().addClass('sub_list_active');
                        }
                    });
                    let id = window.localStorage.getItem('activemenu');
                    $('.menuclick').each(function (i) {
                        let menuid = $(this).attr('data-menuid');
                        if (menuid === id) {
                            $(this).closest('ul').closest('.left-sub-menu, .collapsible-body-content').css('display', 'block');
                            $(this).closest('li').addClass('side_active');
                            $(this).closest('li').closest('ul').closest('div').closest('li').addClass('active');
                            console.log("here menu");
                        }
                    });
                    $('form').each(function () {
                        var id = $(this).attr('id');
                        if (id === undefined) {
                            let numbar = Math.random();
                            numbar = numbar.toString().replace('0.', 'Form-id-');
                            id = numbar;
                            $(this).attr('id', id);
                        }
                        WebSite.setForm("#" + id)
                    });

                    $("form").submit(function (e) {
                        var id = $(this).attr('id');
                        WebSite.showLoader();
                        if (id === undefined) {
                            let numbar = Math.random();
                            numbar = numbar.toString().replace('0.', 'Form-id-');
                            id = numbar;
                            $(this).attr('id', id);
                        }
                        $('.req-flag').remove();
                        WebSite.ActiveField();
                        $('.select-dropdown-error').removeClass('select-dropdown-error');
                        $('.field-validation-error').remove();
                        WebSite.parseAttr("#" + id, e);
                    });
                });
                function ValidateEmail(mail) {
                    if (/^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9-]+(?:\.[a-zA-Z0-9-]+)*$/.test(mail)) {
                        return (true)
                    }
                    return (false)
                }
                function postData() {
                    var homepage = {
                        MenuID: menuid,
                        SectionID: ids,
                        SectionName: names,
                        Descriptions: Description
                    }
                    $.ajax({
                        type: "POST",
                        url: "/page/createpagewithdata",
                        datatype: "json",
                        contentType: "application/json; charset=utf-8",
                        data: JSON.stringify(homepage),
                        success: function (result) {
                            WebSite.showmessage("Page Update Successfully", 1);
                            setTimeout(function () {
                                $("#mastermsg").empty();
                                window.location.reload();
                            }, 2000);
                        }, error: function (xhr) {
                            console.log(xhr);
                        }
                    })
                }
                function PreviewData() {
                    WebSite.showmessage("Create a Preview Page. Please wait...", 1);
                    $("#mastermsg").append(msg);
                    var homepage = {
                        MenuID: menuid,
                        SectionID: ids,
                        SectionName: names,
                        Descriptions: Description
                    }
                    $.ajax({
                        type: "POST",
                        url: "/page/previewpagewithdata",
                        datatype: "json",
                        contentType: "application/json; charset=utf-8",
                        data: JSON.stringify(homepage),
                        success: function (result) {
                            if (result == 2) {
                                WebSite.showmessage("Unable to create the Preview", 2);
                            } else {
                                WebSite.showmessage("Preview Page is ready.", 1);
                                setTimeout(function () {
                                    $("#mastermsg").empty();
                                    window.location.href = result.previewUrl
                                }, 2000);
                            }
                            $("#mastermsg").html(msg);
                        }
                    })
                }

                $(document).on("click", "#saveButton,#preview", function () {
                    ids = [];
                    names = [];
                    vals = [];
                    menuid = $('#selected').val();
                    if (menuid === "00000000-0000-0000-0000-000000000000") {
                        var msg = $.parseHTML('<div class="alert btn-danger alert-dismissible text-center" role="alert"><strong>Please Select Page</strong></div>');
                        $("#mastermsg").append(msg);
                        setTimeout(function () { $("#mastermsg").empty(); }, 1000);
                        return;
                    }
                    $.each($('ol.simple_with_drop div.description'), function (ind) {
                        $(this).attr('id', 'content-' + parseInt(ind + 1));
                    });
                    $.each($('ol.simple_with_drop div.sectionid'), function () {
                        ids.push($(this).attr('data-sectionid'));
                    });
                    $.each($('ol.simple_with_drop span.sectionname'), function () {
                        names.push($(this).attr('data-name'));
                    });
                    $.each($('ol.simple_with_drop div.description'), function () {
                        var Desc = $.parseHTML($(this).html());
                        for (var i = 0, n = Desc.length; i < n; i++) {
                            vals.push(Desc[i].nodeValue);
                        }
                        Description = vals;
                    });
                    if (checkDuplicate()) {
                        if ($(this).attr("id") == "preview") {
                            PreviewData();
                        } else {
                            postData();
                        }
                    }
                });

                $(".inputdata").keyup(function () {
                    var inputvalue;
                    var target;
                    $("div.collapse").removeClass("show");
                    $("li").css("backgroundColor", "");
                    inputvalue = $.trim($("input.inputdata").val().toLowerCase());
                    $(".collapse.list span").each(function () {
                        if (($(this).attr("data-name").toLowerCase()) == inputvalue) {
                            target = $($(this.parentElement)).attr("data-content")
                            $("div#" + target + ".collapse").addClass("show");
                            $(this.parentElement).css("backgroundColor", "#46800045");

                        }
                    });
                });

                $("#filterform").submit(function (e) {
                    var search = $("#searchEvent").val();
                    if (search != undefined) {
                        if (search.trim().length == 2 || search.trim().length == 1) {
                            e.preventDefault();
                            $("#searchEvent").closest('div').find("#searchEventerror").html("Minimum 3 character");
                            setTimeout(function () {
                                $("#loader").addClass("hide");
                            }, 400);
                        }
                    }
                });
                $(document).on('click', '.cancelpopup', function () {
                    let link = $(this).attr('data-reload');
                    if (link == 'javascript:void(0)') {
                        window.location.reload();
                        return;
                    }
                    window.location.href = link;
                })
                $(document).on('change', 'select', function () {
                    let drpval = $(this).val();
                    if (drpval !== "") {
                        $(".field-validation-error").remove();
                        $(this).closest('div').find('.select-dropdown').removeClass('select-dropdown-error');
                    }
                });
                $(document).on('click', '.confirmcancellation', function () {
                    //let id = $("#bookingref").val();
                    //let href = "/bookingqueue/updatebookingstatus?bookingref=" + id+"&" + "BookingStatus=8";
                    //if (href != "javascript:void(0)") {
                    //    window.location.href = href;
                    //}
                    $('.ProductCancellation').removeClass('hide');
                    $('[data-area="cancellationheader"]').removeClass('hide');
                    $(".modal").removeClass('show');
                    $(document).find('[data-id="billing_tab_4"]').trigger('click');
                })
                $(document).on("submit", "form", function (e) {

                    document.body.setAttribute('style', 'overflow:hidden;');
                    setTimeout(function () { document.body.setAttribute('style', 'overflow:visible;'); }, 500);
                });
                $("#changesidemenu").click(function () {
                    mangesideMenu(true);
                });
                $(".loadpartialview").change(function () {
                    let paymentid = $(this).val();
                    let appendid = $(this).attr('data-appendid');
                    let appendclass = $(this).attr('data-appendclass');
                    let path = $(this).attr('data-path');
                    WebSite.LoadPartialView(path + paymentid, appendid, "appendclass")
                });
                function mangesideMenu(userchange) {
                    let cls = 'grid_off';
                    let pin = 'grid_on';
                    let prevcls = window.localStorage.getItem('changesidemenu');
                    if (prevcls == null) {
                        prevcls = 'grid_on';
                    }
                    if (prevcls == pin) {
                        $("#pinsidemenu").addClass('pin');
                        $(".mdl-layout__content").addClass("manage-side-menu");
                        $("#pinsidemenu").find('header').find('i').html(pin);
                    } else if (cls == prevcls) {
                        $("#pinsidemenu").removeClass('pin is-visible');
                        $(".mdl-layout__content").removeClass("manage-side-menu");
                        $("#pinsidemenu").find('header').find('i').html(cls);
                    }
                    if (userchange) {
                        if (prevcls == pin) {
                            prevcls = cls;
                        } else {
                            prevcls = pin;
                        }
                        window.localStorage.setItem("changesidemenu", prevcls);
                        mangesideMenu(false);
                    }
                }
                $(window).on('load', function () {
                    mangesideMenu(false);
                    this.setTimeout(function () {
                        WebSite.hideLoader();
                    }, 1000);
                });
                $.ajaxSetup({
                    beforeSend: function () {
                        $("#loader").removeClass("hide");
                    }, error: function () {
                        $("#loader").addClass("hide");
                        setTimeout(function () {
                            WebSite.hideLoader();
                        }, 1000);
                    },
                    complete: function () {
                        $("#loader").addClass("hide");
                        setTimeout(function () {
                            $("#loader").addClass("hide");
                        }, 1000);
                    }
                });
                $("#exportoexcel,#exportoexceldynamicdata").click(function () {
                    setTimeout(function () {
                        WebSite.hideLoader();
                    }, 1500);
                });

                $(document).on('click', '.checkedbox', function () {
                    let ischecked = $(this).prop('checked');
                    if (ischecked == true) {
                        $(this).prop('checked', true);
                        $(this).val(true);
                    } else {
                        $(this).prop('checked', false);
                        $(this).val(false);
                    }
                });
                $(".partialemail").click(function () {
                    let url = $(this).attr('data-url');
                    WebSite.AskForView(url);
                });
                $(".composemail").click(function () {
                    let url = $(this).attr('data-url');
                    WebSite.ComposeView(url);
                    $('#email-dialog').attr('open', 'open');
                });
                $(".showview").click(function () {
                    let url = $(this).attr('data-url');
                    WebSite.AskForView(url);
                });
                $(".setstartup").click(function () {
                    let url = $(this).attr('data-url');
                    let menuid = $(this).attr('data-id');
                    let obj = {
                        MenuID: menuid
                    };
                    WebSite.PostWithOutPutModel(url, obj);
                });
                $(".showemails").click(function () {
                    let url = $(this).attr('data-url');
                    let id = $(this).attr('id');
                    var obj = {
                        FilterGuidID: id
                    }
                    WebSite.ShowEmail(url, obj);
                });
                $(document).on('click', '#deletedno-close-modal', function () {
                    $('#show-dialog').removeAttr('open');
                    $('#show-dialog').attr('close');
                });
                //remove image
                $(".removeimg").click(function () {
                    var all = $("#Carousel").val();
                    var singleimg = $(this).closest('.img-remove').find(".singleimg").val();
                    all = all.replace(singleimg, "");
                    var lstall = all.split(",");
                    if (lstall.length != 0) {
                        if (lstall[0] == "") {
                            lstall.shift();
                        }
                        if (lstall[lstall.length - 1] == "") {
                            lstall.pop();
                        }
                        all = lstall.toString();
                        all = all.replace(",,", ",");
                    }
                    console.log(all);
                    $("#Carousel").val(all);
                    $(this).closest('.img-remove').closest('li').remove();
                });
                //end remove image               
                //deletecollection
                $(document).on('click', '.deletecollection', function () {
                    var categoryid = $(this).attr('data-id');
                    var classid = 'deleteCollectionByID';
                    WebSite.AskForDelete("/admin/DeleteCollection", classid, categoryid);
                });
                $(document).on('click', '.deleteCollectionByID', function () {
                    var categoryid = $(this).attr('data-id');
                    var param = { CategoryID: parseInt(categoryid) };
                    WebSite.Post("/admin/DeleteCollection", param);
                });
                //viewCollection
                $(document).on('click', '.collectiondetail', function () {
                    var countryid = $(this).attr('data-id');
                    var classid = 'deletecollectionByID';
                    var parentid = $(this).attr('data-pid');
                    WebSite.AskForDelete('/admin/collectiondetail?CategoryID=' + countryid + '&ParentID=' + parentid, classid);
                });

                //deleteCountry
                $(document).on('click', '.deletecountry', function () {
                    var countryid = $(this).attr('data-id');
                    var classid = 'deleteCountryByID';
                    WebSite.AskForDelete("/admin/DeleteCountry", classid, countryid);
                });
                $(document).on('click', '.deleteCountryByID', function () {
                    var countryid = $(this).attr('data-id');
                    var param = { CountryID: parseInt(countryid) };
                    WebSite.Post("/admin/DeleteCountry", param);

                });

                //branch
                $(document).on('click', '.deletethis', function () {
                    let id = $(this).attr('data-id');
                    let url = $(this).attr('data-deleteurl');
                    let classid = 'deletethisid';
                    WebSite.AskForDelete(url, classid, id);
                });
                $(document).on('click', '.approvethis', function () {
                    let id = $(this).attr('data-id');
                    let url = $(this).attr('data-approveurl');
                    let classid = 'approvethisid';
                    WebSite.AskForApprove(url, classid, id);
                });
                $(document).on('click', '.approvethisid', function () {
                    if (this.disabled) { return; }
                    let id = $(this).attr('data-id');
                    let url = $(this).attr('data-approveurl');
                    let settingId = $('#approveSettingSelect').val() || null;
                    $(this).prop('disabled', true).html('<svg class="animate-spin h-4 w-4 mr-2 inline-block" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24"><circle style="opacity:.25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle><path style="opacity:.75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"></path></svg>Approving...');
                    WebSite.Post(url, { ApprovedGuidID: id, CourseAdmissionSettingId: settingId });
                });
                $(document).on('click', '.img-src-varaint-remove', function () {
                    $(this).addClass('hide');
                    let id = $(this).closest('.img_varaint_wapper').find('.image-attribute-set').attr('id');
                    id = id.replace('img_', '');
                    $("#imgvariant_" + id).val('');
                    $("#imgvariant_" + id).attr('src', '');
                    $(this).closest('.img_varaint_wapper').find('.image-attribute-set').addClass('hide');
                    $(this).closest('.img_varaint_wapper').find('.variant_color_input').removeClass('hide');
                    $(this).closest('.img_varaint_wapper').find('.variant_color_input').removeClass('hide');
                });
                $(document).on('click', '.img-src-varaint', function () {
                    let src = $(this).attr('src');

                    let guidid = $('.selected').attr('id');
                    $("#img_" + guidid).attr('src', src);
                    $("#img_" + guidid).attr('src', src);
                    $("#img_" + guidid).removeClass('hide');
                    $("#imgvariant_" + guidid).val(src);
                    $("#img_" + guidid).closest('div').find(".variant_color_input").addClass('hide');
                    $("#img_" + guidid).closest('div').find('.img-src-varaint-remove').removeClass('hide');
                    $("#" + guidid).removeClass('.selected');
                    $(".btn_cross").click();

                });
                $(document).on('click', '.variant-display', function () {
                    let id = $(this).attr('id');
                    $('.variant-display').removeClass('selected');
                    $(this).addClass('selected');
                    WebSite.ShowVariant(id);
                });
                $(document).on('click', '#variant_popup_cancel', function () {
                    $(".client_popup").hide();
                })
                $(document).on('click', '.deletethisid', function () {

                    let id = $(this).attr('data-id');
                    let url = $(this).attr('data-deleteurl');
                    let hasguid = false;
                    if (id.split('-').length !== 1) {
                        hasguid = true;
                    }
                    if (id !== undefined && !hasguid) {
                        id = parseInt(id);
                        let param = { DeletedID: id };
                        WebSite.Post(url, param);
                    } else {
                        let param = { DeletedGuidID: id };
                        WebSite.Post(url, param);
                    }


                });
                //adduser 
                $(document).on('change', '.effect-onselect', function () {
                    let changeclass = $(this).data('change');
                    let optionsclassname = $(this).data('options');
                    $("." + changeclass).closest('.changebranch').find('.select-dropdown').val('');
                    let id = $(this).val();
                    $("." + changeclass).val('00000000-0000-0000-0000-000000000000');
                    $("." + optionsclassname).addClass('hide');
                    if (id != "") {
                        let idclass = "." + id;
                        $(idclass).removeClass('hide');
                    }

                })
                //$("select").change(function () {
                //    let changeclass = $(this).data('change');
                //    $('select').material_select();
                //    let id = $(this).val();
                //    $(".changebranch").
                //        $("#BranchGUID").val('00000000-0000-0000-0000-000000000000');
                //    $(".branchname").addClass('hide');
                //    $("." + id).removeClass('hide');

                //});
                //Clear Filter
                $(document).on('click', '.resetform', function () {
                    location.href = window.location.pathname;
                });
                $(document).on('click', '.showdiv', function () {
                    let hide = $(this).attr('data-hide');
                    $('#' + hide).toggle();
                });
                //end
                var crop_max_width = 400;
                var crop_max_height = 400;
                var jcrop_api;
                var canvas;
                var context;
                var image;
                var prefsize;
                $("#imgInp").hide();
                function loadImage(input) {
                    var isImage = input.value.toLowerCase();
                    isImage = isImage.split('.');
                    isImage = isImage[isImage.length - 1];
                    if (isImage === 'png' || isImage === 'jpg' || isImage === 'jpeg') {
                        if (input.files && input.files[0]) {
                            var reader = new FileReader();
                            canvas = null;
                            reader.onload = function (e) {
                                image = new Image();
                                image.onload = validateImage;
                                image.src = e.target.result;
                            };
                            reader.readAsDataURL(input.files[0]);
                            $("#loader").addClass("hide");
                        }
                    }
                    else {
                        var alertmessage = '<div class="alert alert-danger alert-dismissible text-center" role="alert">';
                        alertmessage += '<button type="button" class="close" data-dismiss="alert" aria-label="Close"><span aria-hidden="true">×</span></button>';
                        alertmessage += 'Please select image format only.... Like .png, .jpg, jpeg</div>';
                        $("#mastermessage").html(alertmessage);
                        var src = $("#userimg").val();
                    }
                }
                function validateImage() {
                    if (canvas !== null) {
                        image = new Image();
                        image.onload = restartJcrop;
                        image.src = canvas.toDataURL('image/png');
                    } else restartJcrop();
                }
                function restartJcrop() {
                    if (jcrop_api != null) {
                        jcrop_api.destroy();
                    }
                    $("#views").empty();
                    $("#views").append("<canvas id=\"canvas\">");
                    canvas = $("#canvas")[0];
                    context = canvas.getContext("2d");
                    canvas.width = image.width;
                    canvas.height = image.height;
                    context.drawImage(image, 0, 0);
                    $("#canvas").Jcrop({
                        onSelect: selectcanvas,
                        onRelease: clearcanvas,
                        boxWidth: crop_max_width,
                        boxHeight: crop_max_height
                    }, function () {
                        jcrop_api = this;
                    });
                    clearcanvas();
                }
                function clearcanvas() {
                    prefsize = {
                        x: 0,
                        y: 0,
                        w: canvas.width,
                        h: canvas.height
                    };
                    selectcanvas(null);
                }
                function selectcanvas(coords) {
                    if (coords !== null) {
                        prefsize = {
                            x: Math.round(coords.x),
                            y: Math.round(coords.y),
                            w: Math.round(coords.w),
                            h: Math.round(coords.h)
                        };
                    }
                    else {
                        jcrop_api.focus();
                        jcrop_api.animateTo([50, 50, 100, 100]);
                        jcrop_api.setOptions({
                            minSize: [150, 150],
                            aspectRatio: 4 / 4
                        });
                        jcrop_api.focus();
                        $('#canvas').Jcrop({
                        }, function () {
                            jcrop_api = this;
                            jcrop_api.animateTo([50, 50, 100, 100]);
                            // Setup and dipslay the interface for "enabled"
                            $('#can_click,#can_move,#can_size').attr('checked', 'checked');
                            $('#ar_lock,#size_lock,#bg_swap').attr('checked', false);
                            $('.requiresjcrop').show();
                        });
                    }
                }
                function applyCrop() {
                    canvas.width = prefsize.w;
                    canvas.height = prefsize.h;
                    context.drawImage(image, prefsize.x, prefsize.y, prefsize.w, prefsize.h, 0, 0, canvas.width, canvas.height);
                    validateImage();
                }
                function applyScale(scale) {
                    if (scale === 1) return;
                    canvas.width = canvas.width * scale;
                    canvas.height = canvas.height * scale;
                    context.drawImage(image, 0, 0, canvas.width, canvas.height);
                    validateImage();
                }
                function applyRotate() {
                    canvas.width = image.height;
                    canvas.height = image.width;
                    context.clearRect(0, 0, canvas.width, canvas.height);
                    context.translate(image.height / 2, image.width / 2);
                    context.rotate(Math.PI / 2);
                    context.drawImage(image, -image.width / 2, -image.height / 2);
                    validateImage();
                }
                function applyHflip() {
                    context.clearRect(0, 0, canvas.width, canvas.height);
                    context.translate(image.width, 0);
                    context.scale(-1, 1);
                    context.drawImage(image, 0, 0);
                    validateImage();
                }
                function applyVflip() {
                    context.clearRect(0, 0, canvas.width, canvas.height);
                    context.translate(0, image.height);
                    context.scale(1, -1);
                    context.drawImage(image, 0, 0);
                    validateImage();
                }
                $(".img").change(function () {
                    $("#myprofilecrop").attr('open', 'open');
                    loadImage(this);
                });
                $("#cropbutton").click(function (e) {
                    applyCrop();
                    $('#savebutton').removeClass('d-none');
                    $("#cropbutton").attr('disabled', false);
                    $("#savebutton").attr('disabled', false);
                });

                $("#scalebutton").click(function (e) {
                    var scale = prompt("Scale Factor:", "1");
                    applyScale(scale);
                });
                $("#rotatebutton").click(function (e) {
                    applyRotate();
                });
                $("#hflipbutton").click(function (e) {
                    applyHflip();
                });
                $("#vflipbutton").click(function (e) {
                    applyVflip();
                });
                $(document).on('click', '.openRight', function () {
                    let id = $(this).attr('data-traget');
                    let width = $(this).attr('data-width');
                    $(id).css('width', width);
                    document.body.style.backgroundColor = "rgba(0,0,0,0.4)";
                });
                $(document).on('click', '.closebtn', function () {
                    $(".rightside-menu").removeAttr('style');
                });
                $(".clickinputforimage").click(function () {
                    $(this).closest('div').find('.form-image-input').click();

                });
                $(document).on('click', '.sendcomposemail', function () {
                    $(".field-validation-valid").html("");
                    let SendEmail = $("#SendEmail").val();
                    let EmailID = $("#SendTo").val();
                    let FromName = $("#FromName").val();
                    let draft = $(this).attr('data-type');
                    if (draft == "draft") {
                        draft = true;
                    } else {
                        draft = false;
                    }
                    let mailcontent = CKEDITOR.instances.mailcontent.getData();
                    let Subject = $("#Subject").val();
                    let allright = true;
                    if (Subject == "") {
                        $("#Subjecterror").html("This field is required.");
                        allright = false;
                    }
                    if (SendEmail == "") {
                        $("#SendEmailerror").html("This field is required.");
                        allright = false;
                    }
                    if (EmailID == "") {
                        $("#SendToerror").html("This field is required.");
                        allright = false;
                    }
                    if (FromName == "") {
                        $("#FromNameerror").html("This field is required.");
                        allright = false;
                    }
                    if (allright) {
                        let composemail = {
                            SendEmail: SendEmail,
                            EmailID: EmailID,
                            Subject: Subject,
                            FromName: FromName,
                            MainContent: mailcontent,
                            Draft: draft,
                            Attachment: ""
                        }
                        var data = new FormData();
                        //var files = $('#attachment').files;
                        var totalfiles = document.getElementById('attachment').files.length;
                        for (var index = 0; index < totalfiles; index++) {
                            data.append("files[]", document.getElementById('attachment').files[index]);
                        }
                        data.append("UploadLocation", "\\Email\\Compose\\");
                        data.append("FileInitials", "attachment");
                        //data.append('file', files);
                        $.ajax({
                            url: `${location.protocol}//${window.location.host}/FileUpload/UploadFilesWihtLocation`,
                            type: 'post',
                            data: data,
                            contentType: false,
                            processData: false,
                            success: function (response) {
                                composemail.Attachment = response.toString();
                                WebSite.SendComposeMail(composemail);
                            },
                        });

                    }

                });
                function binddatePicker() {

                }
                $(document).on("change", "#Filter_FirstSearch", function (e) {
                    let search = $(this).val();
                    $("#Filter_FirstValue").attr("name", "Filter.FirstValue");
                    $("#FirstValue_letter").attr('name', "Filter.FirstValues");
                    $("#Filter_FirstValue").removeClass("hide");
                    $("#FirstValue_letter").addClass("hide");
                    if (search == "DepartureDate" || search == "ReturnDate") {
                        $("#Filter_FirstValue").attr("name", "Filter.FirstValues");
                        $("#Filter_FirstValue").addClass('hide');
                        $("#FirstValue_letter").attr('name', "Filter.FirstValue");
                        $("#FirstValue_letter").removeClass('hide');
                    }
                });
                $(document).on("change", "#Filter_SecondSearch", function () {
                    let search = $(this).val();
                    $("#Filter_SecondValue").attr("name", "Filter.SecondValue");
                    $("#SecondValue_letter").attr('name', "Filter.SecondValues");
                    $("#Filter_SecondValue").removeClass("hide");
                    $("#SecondValue_letter").addClass("hide");
                    if (search == "DepartureDate" || search == "ReturnDate") {
                        $("#Filter_SecondValue").attr("name", "Filter.SecondValues");
                        $("#Filter_SecondValue").addClass('hide');
                        $("#SecondValue_letter").attr('name', "Filter.SecondValue");
                        $("#SecondValue_letter").removeClass('hide');
                    }
                });
                $(document).on('change', ".form-image-inputs-banner", function () {
                    var currentthis = this;
                    var fileName = $(this).val();
                    var imgid = $(this).attr('data-imgid');
                    $("#" + imgid).closest('div').find('.cross-button').removeClass('hide');
                    $("#" + imgid).closest('div').find('.imagesrc').removeClass('hide');
                    var idxDot = fileName.lastIndexOf(".") + 1;
                    var extFile = fileName.substr(idxDot, fileName.length).toLowerCase();
                    if (extFile == "jpg" || extFile == "jpeg" || extFile == "png" || extFile == "gif") {

                        if (this.files && this.files[0]) {
                            var reader = new FileReader();
                            reader.onload = function (e) {
                                $(currentthis).closest('div').find('img').attr('src', e.target.result);
                                $("#" + imgid).attr('src', e.target.result);
                                $("#" + imgid).closest('a').attr('href', e.target.result);
                                $("#" + imgid).removeClass('hide');
                                $("#" + imgid).closest('.input-field').find('span').removeClass('hide')
                            };
                            reader.readAsDataURL(this.files[0]);
                        }
                    } else {
                        $('.form-image-error').html("Only jpg/jpeg,gif and png files are allowed!");
                    }
                });
                $(document).on('change', ".form-image-inputs", function () {
                    var currentthis = this;
                    var fileName = $(this).val();
                    var imgid = $(this).attr('data-imgid');
                    $("#" + imgid).closest('div').find('.cross-button').removeClass('hide');
                    $("#" + imgid).closest('div').find('.imagesrc').removeClass('hide');
                    var idxDot = fileName.lastIndexOf(".") + 1;
                    var extFile = fileName.substr(idxDot, fileName.length).toLowerCase();
                    if (extFile == "jpg" || extFile == "jpeg" || extFile == "png" || extFile == "gif") {

                        if (this.files && this.files[0]) {
                            var reader = new FileReader();
                            reader.onload = function (e) {
                                $(currentthis).closest('div').find('img').attr('src', e.target.result);
                                $("#" + imgid).attr('src', e.target.result);
                                $("#" + imgid).closest('a').attr('href', e.target.result);
                                $("#" + imgid).removeClass('hide');
                                $("#" + imgid).closest('.input-field').find('span').removeClass('hide')
                            };
                            reader.readAsDataURL(this.files[0]);
                        }
                    } else {
                        $('.form-image-error').html("Only jpg/jpeg,gif and png files are allowed!");
                    }
                });

                //App Form 
                //end app form
                $(document).on('click', '.mdl-textfield__input', function () {
                    $(this).closest('div').addClass('is-focused');
                });
                $(document).on('click', '.notification-delete', function () {
                    let notificationid = $(this).attr('data-id');
                    $(this).closest('a').remove();
                    let count = $("#notification").attr('data-badge');
                    count = parseInt(count);
                    if (count == 1) {
                        $("#notification").attr('data-badge', 0);
                    } else {
                        $("#notification").attr('data-badge', count - 1);
                    }
                    let obj = {
                        Notificationid: notificationid
                    }
                    WebSite.DeleteNotification(obj);
                });
                $("[data-toggle=mdl-dialog]").click(function () {
                    $($(this).data("target")).attr('open', 'open');
                });
                $(document).on('blur', '.mdl-textfield__input', function () {
                    var inputval = $(this).val();
                    if (inputval == undefined || inputval == "") {
                        $(this).closest('div').removeClass('is-dirty');
                    } else {
                        $(this).closest('div').addClass('is-dirty');
                    }
                    $(this).closest('div').removeClass('is-focused');
                });



                $(document).on('change', '.valid-file-size', function () {
                    var currentthis = this;
                    var fileName = $(this).val();
                    var size = parseInt($(this).attr('data-maxsize'));
                    size = size * 1024;
                    var idxDot = fileName.lastIndexOf(".") + 1;
                    var extFile = fileName.substr(idxDot, fileName.length).toLowerCase();
                    if (extFile == "jpg" || extFile == "jpeg" || extFile == "png" || extFile == "pdf") {
                        if (this.files && this.files[0]) {
                            var reader = new FileReader();
                            reader.onload = function (e) {
                                if (extFile != "pdf") {
                                    $(currentthis).closest('div').find('img').attr('src', e.target.result);
                                }
                            };
                            reader.readAsDataURL(this.files[0]);
                        }
                    } else {
                        $("#attachmenterrormsg").html("Only jpg/jpeg/png/pdf and png files are allowed!", 2)
                        WebSite.showmessage("Only jpg/jpeg/png/pdf and png files are allowed!", 2);
                        $(this).val('');
                        return;
                    }
                    // Check if any file is selected. 
                    if (this.files.length > 0) {
                        var file = 0;
                        for (var i = 0; i <= this.files.length - 1; i++) {
                            const fsize = this.files.item(i).size;
                            file += Math.round(fsize / 1024);
                            // The size of the file. 
                        }
                        if (file >= size) {
                            $(this).val('');
                            $("#attachmenterrormsg").html(`"File too Big, please select a file less than ${size} kb `, 2);
                            WebSite.showmessage(`"File too Big, please select a file less than ${size} kb `, 2);
                        }
                    }
                });
                $(".right-option-show").on("contextmenu", function (e) {
                    $('.ds-grd-act').find('.ds-grd-ctx-menu').hide();
                    $(this).find('.ds-grd-act').click();
                    $(this).find('.ds-grd-act').find('.ds-grd-ctx-menu').show();
                    //$(this).find('.showdrop').click();
                    return false;
                });
                $(document).on('click', '#select_all', function () {
                    let ischecked = $(this).prop('checked');
                    if (ischecked == true) {
                        $(".select_all").prop('checked', true);
                    } else {
                        $(".select_all").prop('checked', false);
                    }
                });
                $(document).on('click', '.changelabel', function () {
                    let ischecked = $(this).prop('checked');
                    if (ischecked == true) {
                        $(this).prop('checked', true);
                        $(this).siblings('label').html('YES');
                    } else {
                        $(this).siblings('label').html('NO');
                        $(this).prop('checked', false);
                    }

                });
                $(document).on('click', '.open-div', function () {
                    let id = $(this).attr('data-id');
                    $('.close-div').hide();
                    $(id).toggle();
                });
                $(document).on('click', '.showpage', function (e) {
                    if (e.which == 1) {
                        $(".showpage").removeClass('active-li');
                        $(this).addClass('active-li');
                        let url = $(this).attr('data-url');
                        WebSite.ShowPageByUrl(url);
                    }
                });
                $(document).on('click', '.getsettingform', function () {
                    let appid = $(this).attr('data-appid');
                    WebSite.GetAppSettingPartialForm(appid);
                });
                $(document).on('click', '.accordion', function () {
                    this.classList.toggle("active");
                    let panel = this.nextElementSibling;
                    if (panel.style.display === "block") {
                        panel.style.display = "none";
                    } else {
                        panel.style.display = "block";
                    }
                });
                //reset filter
                $(document).on('click', "#ResetForm", function () {
                    // Reset the form
                    document.getElementById('filterform').reset();
                });
                $(document).on('click', '.btnclose', function () {
                    $(".modal").removeClass('show');
                })
                $(document).on('change', '#rowfetchdrop', function () {
                    let fetch = $(this).val();
                    let qry = window.location.search;

                    if (qry !== "") {
                        let arry = qry.split('&');
                        qry = '';
                        for (var i = 0; i < arry.length; i++) {
                            if (arry[i].includes('Filter.Fetch') > 0) {
                                arry[i] = 'Filter.Fetch=' + fetch;
                            }
                            qry += arry[i] + "&"
                        }
                        if (qry.search('Filter.Fetch') < 0) {
                            qry += 'Filter.Row=0&Filter.Fetch=' + fetch;
                        }
                    }

                    if (qry == "") {
                        qry = '?Filter.Row=0&Filter.Fetch=' + fetch;
                    }
                    let path = window.location.pathname + qry;
                    window.location.href = path;
                });
                $(document).ready(function () {
                    $('.select_people strong').click(function () {
                        $(this).siblings('.select_people_list').slideToggle(500);
                    });
                })

                $(document).on("click", function (event) {

                    var $trigger = $(".select_people");
                    $(".search_flight").hide();
                    $("#subagentlist").remove();
                    $(".search_postcode").hide();
                    $(".search_passenger").hide();
                    /*$(".search_hotel").hide();*/
                    if ($trigger !== event.target && !$trigger.has(event.target).length) {
                        $(".select_people_list").slideUp("fast");
                    }
                });
                $(document).on('click', 'a', function () {
                    let href = $(this).attr('href');
                    let hishideref = $(this).data('dnthide');
                    if (href === undefined || href.includes("javascript") || href.includes("#")) {
                        if (hishideref != "yes") {
                            WebSite.hideLoader();
                            setTimeout(function () {
                                WebSite.hideLoader();
                            }, 500);
                        }

                    } else {
                        WebSite.showLoader();
                    }

                })
                //$('input[type=number]').each(function () {
                //    val = $(this).val();
                //    if (val == "" || val == undefined) {
                //        $(this).val(0);
                //    }
                //});
                $(".decimalinput").each(function (e) {
                    val = $(this).val();
                    $(this).attr('type', 'text');
                    if (val == "" || val == undefined) {
                        $(this).val('0.0000');
                    }
                });
                $(document).on('keypress', '.decimalinput', function (evt) {
                    let charCode = (evt.which) ? evt.which : evt.keyCode;
                    if (charCode != 46 && charCode > 31
                        && (charCode < 48 || charCode > 57))
                        return false;
                    return true;
                });
                $("#btn_sendquality_drop").click(function () {
                    let val = $("#sendqualti_dropdown").val();
                    if (val == "sendqualitychecks") {
                        sendQualityChecks();
                    }
                });
                $(document).on("click", ".menuclick", function () {
                    let menuid = $(this).data("menuid");
                    let data = '';
                    if ($('.extra_menu_list').find('.' + menuid).children().first().find('a').attr('href') != 'javascript:void(0);') {
                        data = $('.extra_menu_list').find('.' + menuid).children().first().find('a').attr('href');
                    } else {
                        data = $('.extra_menu_list').find('.' + menuid).children().first().find('ul').children().first().find('a').attr('href');
                    }
                    if (data != undefined) {
                        WebSite.showLoader();
                        window.location.href = data;
                    }
                });

                $(document).on('click', '.collapsible-header', function () {
                    let menuopen = [];
                    let menus = window.localStorage.getItem("menuopen");
                    menuopen = JSON.parse(menus);
                    let id = $(this).attr('id');
                    if (menuopen == null) {
                        menuopen = [];
                        menuopen.push(id);
                    }
                    if (menuopen.length == 0) {
                        menuopen.push(id);
                    }
                    if ($(this).parent().find('.collapsible-body').hasClass('hide')) {
                        $(this).parent().find('.collapsible-body').removeClass('hide');
                        $(this).parent().find('.collapsible-body').addClass('show');
                        menuopen.push(id);
                    } else {
                        $(this).parent().find('.collapsible-body').removeClass('show');
                        $(this).parent().find('.collapsible-body').addClass('hide');
                        let count = menuopen.length;
                        for (var i = 0; i < count; i++) {
                            if (menuopen[i] == id) {
                                menuopen.splice(i, 1);
                            }
                        }
                    }
                    $(this).attr('data-menuid', 'open-menu');
                    window.localStorage.setItem("menuopen", JSON.stringify(menuopen))
                });

                $(document).on('blur focus keyup keydown', '.all-capital', function () {
                    let val = $(this).val();
                    $(this).val(val.toUpperCase());
                })
                $(document).on('blur focus keyup keydown', '.js-all-capital', function () {
                    let val = $(this).val();
                    $(this).val(val.toUpperCase());
                })
                $(document).on('blur focus keyup keydown', '.capital', function () {
                    let str = $(this).val();
                    str = str.replace(/(^|\s)\S/g, letter => letter.toUpperCase());
                    $(this).val(str);
                })

                //Time Formated
                $(document).on('focus keyup keydown', '.time24hr', function (e) {

                    if (e.keyCode == 8) {
                        return;
                    }

                    e = (e) ? e : window.event;
                    let charCode = (e.which) ? e.which : e.keyCode;

                    if (charCode > 31 && (charCode < 48 || charCode > 58) && (charCode > 105 || charCode < 96)) {
                        return false;
                    } else {
                        let dataval = $(this).val();
                        if (dataval.length > 5) {
                            dataval = dataval.substr(0, 5);
                            $(this).val(dataval);
                        }
                        if (dataval != "") {
                            if (parseInt(dataval.charAt(0)) > 2) {
                                $(this).val('0' + dataval.charAt(0));
                            }

                            if (parseInt(dataval.charAt(0)) > 1 && parseInt(dataval.charAt(1)) > 3) {
                                alert("Accept only 24hrs format!");
                                $(this).val(dataval.charAt(0) + '0');
                            }
                            if (dataval.charAt(1) == ":") {
                                $(this).val('0' + dataval.charAt(0) + dataval.charAt(1));
                            }
                            if (dataval.charAt(1) != ":" && dataval.charAt(1) != "" && dataval.charAt(2) != ":") {
                                $(this).val(dataval.charAt(0) + dataval.charAt(1) + ':');
                            }
                            if (parseInt(dataval.charAt(3)) > 5) {
                                alert("Accept only 24hrs format!");
                                $(this).val(dataval.charAt(0) + dataval.charAt(1) + ':' + '0');
                            }

                        }

                    }
                });



                $(document).on('blur', '.time24hr', function (e) {
                    let dataval = $(this).val();
                    if (dataval != "") {
                        if (dataval.length == 1 && dataval.charAt(0) < 3) {
                            $(this).val('0' + dataval.charAt(0) + ':00');
                        }
                        if (dataval.length == 2) {
                            $(this).val(dataval.charAt(0) + dataval.charAt(1) + ':00');
                        }
                        dataval = $(this).val();
                        dataval = dataval.replace('::', ':');
                        $(this).val(dataval);
                        if (dataval.length == 3) {
                            $(this).val(dataval.charAt(0) + dataval.charAt(1) + dataval.charAt(2) + '00');
                        }
                        if (dataval.length == 4) {
                            $(this).val(dataval.charAt(0) + dataval.charAt(1) + dataval.charAt(2) + dataval.charAt(2) + '0');
                        }
                        dataval = $(this).val();
                        dataval = dataval.replace('::', ':');
                        $(this).val(dataval);
                        if (dataval.length == 4) {
                            $(this).val(dataval + '0');
                        }

                    }
                });
                $(document).on('keypress', '#CPostalCode', function (e) {
                    if (e.keyCode === 13) {
                        $(".searchpostalcode").click();
                    }
                });
                $(document).on('keypress', '#search_client_booking', function (e) {
                    if (e.keyCode === 13) {
                        $("#search_button_client").click();
                    }
                });
                $(document).on('click', '.reset-form-button', function () {
                    $('input[type=password],input[type=radio],input[type=time],input[type=date],input[type=email],input[type=text],textarea,input[type=number],select').each(function () {
                        $(this).val("");
                    });
                    $("select").material_select();
                });
                $(document).on('click', '.date-picker', function (e) {
                    $(this).datepicker({
                        format: "dd/mm/yyyy",
                        todayHighlight: true,
                        autoclose: true
                    }).on('change', function (ev) {
                        $(this).datepicker('hide');
                    });

                });
                //$('.date-picker').datepicker({
                //    format: "dd/mm/yyyy",
                //    todayHighlight: true,
                //    autoclose: true
                //});
                $(document).on('keypress', '#PassengerSearch', function (e) {
                    if (e.keyCode === 13) {
                        $("#passenger_search_button").click();
                    }
                });
                $(document).on('keypress', '#Filter_Search', function (e) {
                    if (e.keyCode === 13) {
                        $(this).closest('form').find(".btn-booking-queue-search")[0].click();
                    }
                });
                $(document).on('keypress', '#bookingrefinvoice', function (e) {
                    if (e.keyCode === 13) {
                        $("#bookingcartsearch").click();
                    }
                });
                $(document).on('keypress', '#CCarName', function (e) {
                    if (e.keyCode === 13) {
                        $(".searchcar").click();
                    }
                });
                $(document).on('keypress', '#HHotelName', function (e) {
                    if (e.keyCode === 13) {
                        $(".searchhotel").click();
                    }
                });
                $(document).on('keypress', '#PServiceName', function (e) {
                    if (e.keyCode === 13) {
                        $(".searchpackage").click();
                    }
                });
                $(document).on('click', '.gds_select_li', function () {
                    let id = $(this).data('gdsid');
                    $("#gdsid").val(id);
                    $(".gds_select_li").removeClass("active_title");
                    $(this).addClass("active_title");
                });
                $("#btn_update_status").click(function () {
                    let val = $("#booking_status_select").val();
                    if (val == "cancel") {
                        WebSite.ShowCancellationConfirm();
                    } else {
                        WebSite.showLoader();
                        window.location.href = val;
                    }
                });

                //calendertopopup
                $(document).on('click', '.date_popup', function () {
                    $(this).parent().find('input').focus();
                });
                $(document).on('click', '.collapse_heading .head_txt', function () {
                    $(this).toggleClass('active');
                    $(this).siblings('.collapse_content').toggle();
                });
                //removeimage
                $(document).on('click', '.img-remove', function () {
                    let dataid = $(this).attr('data-remove');
                    let imgsrc = $(this).closest('.input-field').find('a img').attr('src');
                    let dataremoveinputval = $(this).attr('data-remove-inputval');
                    let valimg = $("#" + dataremoveinputval).val();
                    valimg = valimg.replace(imgsrc, '');
                    $("#" + dataremoveinputval).val(valimg);
                    $(this).closest('.input-field').find('a').attr('href', '#');
                    $(this).closest('.input-field').find('a img').attr('src', ' ');
                    $(this).closest('.input-field').find('button').addClass('hide')
                    $(this).attr('src', ' ')

                    $(this).closest('.input-field').find('a').addClass('hide');
                    $('#' + dataid).val('');
                });

                //MenuSave
                $(document).on("click", "#saveButton,#preview", function () {
                    ids = [];
                    names = [];
                    vals = [];
                    menuid = $('#selected').val();
                    if (menuid === "00000000-0000-0000-0000-000000000000") {
                        var msg = $.parseHTML('<div class="alert btn-danger alert-dismissible text-center" role="alert"><strong>Please Select Page</strong></div>');
                        $("#mastermsg").append(msg);
                        setTimeout(function () { $("#mastermsg").empty(); }, 1000);
                        return;
                    }
                    $.each($('ol.simple_with_drop div.description'), function (ind) {
                        $(this).attr('id', 'content-' + parseInt(ind + 1));
                    });
                    $.each($('ol.simple_with_drop div.sectionid'), function () {
                        ids.push($(this).attr('data-sectionid'));
                    });
                    $.each($('ol.simple_with_drop span.sectionname'), function () {
                        names.push($(this).attr('data-name'));
                    });
                    $.each($('ol.simple_with_drop div.description'), function () {
                        var Desc = $.parseHTML($(this).html());
                        for (var i = 0, n = Desc.length; i < n; i++) {
                            vals.push(Desc[i].nodeValue);
                        }
                        Description = vals;
                    });
                    if (checkDuplicate()) {
                        if ($(this).attr("id") == "preview") {
                            PreviewData();
                        } else {
                            postData();
                        }
                    }
                });

                function postData() {
                    var homepage = {
                        MenuGUID: menuid,
                        SectionGUID: ids,
                        SectionName: names,
                        Descriptions: Description
                    }


                    $.ajax({
                        type: "POST",
                        url: "/websitepage/createpagewithdata",
                        datatype: "json",
                        contentType: "application/json; charset=utf-8",
                        data: JSON.stringify(homepage),
                        success: function (result) {
                            WebSite.showmessage("Page Update Successfully", 1);
                            setTimeout(function () {
                                $("#mastermsg").empty();
                                window.location.reload();
                            }, 2000);
                        }, error: function (xhr) {
                            console.log(xhr);
                        }
                    })
                }
                function checkDuplicate() {
                    var allgood = true;
                    for (var i = 0; i <= ids.length; i++) {
                        for (var j = i; j <= ids.length; j++) {
                            if (i != j && ids[i] == ids[j]) {
                                allgood = false;
                                $('ol.simple_with_drop li#dropcheck_' + ids[i]).css({ "background-color": "#46800045" });
                                WebSite.showmessage("This Section is Already Exists!!!", 2);
                            }
                        }
                    }
                    return allgood;
                }
                var dateToday = new Date();
                $(document).on('focus', '.date-picker', function () {
                    $(this).datepicker({
                        minDate: dateToday,
                        changeMonth: false,
                        numberOfMonths: 1,
                        autoclose: true
                    });
                });

                $(document).on('click', '.img-remove-banner', function () {
                    let dataid = $(this).attr('data-remove');
                    $(this).closest('.input-field').find('a').attr('href', '#');
                    $(this).closest('.input-field').find('.description').val('');
                    $(this).closest('.input-field').find('.link').val('');
                    $(this).closest('.input-field').find('.title').val('');
                    $(this).closest('.input-field').find('button').addClass('hide')
                    $(this).attr('src', ' ');
                    $(this).closest('.input-field').remove();
                    $('#' + dataid).val('');
                });

                $(document).on('click', '.img-remove-responsive-banner', function () {
                    let dataid = $(this).attr('data-remove');
                    $(this).closest('.input-field').find('a').attr('href', '#');
                    $(this).closest('.input-field').find('.description').val('');
                    $(this).closest('.input-field').find('.link').val('');
                    $(this).closest('.input-field').find('.title').val('');
                    $(this).closest('.input-field').find('button').addClass('hide')
                    $(this).attr('src', ' ');
                    $(this).closest('.input-field').remove();
                    $('#' + dataid).val('');
                });

                $(document).on('click', '.img-remove-products', function () {
                    $(this).closest('.input-field').find('a').attr('href', '#');
                    $(this).closest('.input-field').find('.image').val('');
                    $(this).closest('.input-field').find('button').addClass('hide')
                    $(this).attr('src', ' ');
                    $(this).closest('.input-field').closest(".image_attribute_section").hide();
                });
                function SaveBanner(imgpath, contentinput) {
                    var divhtml = '';
                    for (i = 0; i < imgpath.length; i++) {
                        let ttl = $('#content').find('.col').length;
                        var image = imgpath[i].toString();
                        divhtml = `<div class="col s4 image_attribute_section"><div class="container product-image input-field">`
                        divhtml += `<a href="${image}" data-lightbox="LogoPathForDocumentHeader" class="img-a-div">`
                        divhtml += `<img src="${image}" height="70" id="documentheaderlogo" class="img-a-div upimage" />`
                        divhtml += `</a>`
                        divhtml += `<input class="hide title" type="text" name="ImageswithOrders[${ttl}].Image"value="${image}" />`;
                        divhtml += `<input class="link" type="text" placeholder="Order Image" name="ImageswithOrders[${ttl}].Order" />`;
                        divhtml += `<button type="button" class="img-remove-banner cross-button" data-remove="removedocumentheader">&times;</button>`
                        divhtml += `</div></div>`
                        $('#content').append(divhtml);
                    }
                };

                $(document).on("change", "#productimages", function () {
                    var imgpath = [];
                    var files = $('#productimages')[0].files;
                    for (var i = 0; i < files.length; i++) {
                        var formdata = new FormData();
                        formdata.append('file', $('#productimages')[0].files[i]);
                        $.ajax({
                            type: 'POST',
                            contentType: false,
                            processData: false,
                            cache: false,
                            url: '/FileUpload/UploadFilesWihtLocation',
                            data: formdata,
                            success: function (data) {
                                imgpath.push(data);
                                if (imgpath.length == files.length) {
                                    SaveBanner(imgpath);
                                }
                            }
                        });
                    }
                })

                //function PreviewData() {
                //    WebSite.showmessage("Create a Preview Page. Please wait...", 1);
                //    $("#mastermsg").append(msg);
                //    var homepage = {
                //        MenuID: menuid,
                //        SectionID: ids,
                //        SectionName: names,
                //        Descriptions: Description
                //    }
                //    $.ajax({
                //        type: "POST",
                //        url: "/page/previewpagewithdata",
                //        datatype: "json",
                //        contentType: "application/json; charset=utf-8",
                //        data: JSON.stringify(homepage),
                //        success: function (result) {
                //            if (result == 2) {
                //                WebSite.showmessage("Unable to create the Preview", 2);
                //            } else {
                //                WebSite.showmessage("Preview Page is ready.", 1);
                //                setTimeout(function () {
                //                    $("#mastermsg").empty();
                //                    window.location.href = result.previewUrl
                //                }, 2000);
                //            }
                //            $("#mastermsg").html(msg);
                //        }
                //    })
                //}
                //$("select").change(function () {
                //    var MenuID = $('#selected').val();
                //    $.ajax({
                //        type: "GET",
                //        url: "/websitepage/createpage",
                //        datatype: "json",
                //        contentType: "application/json; charset=utf-8",
                //        data: { MenuGUID: MenuID },
                //        success: function (data) {
                //            var $data = $(data);
                //            if ($.trim($data.find("ol.simple_with_drop").html()) == '') {
                //                $("ol.simple_with_drop li").remove()
                //            } else {
                //                $("ol.simple_with_drop li").remove()
                //                $('ol.simple_with_drop').append($data.find("ol.simple_with_drop").html())
                //            }
                //            //$('.mdl-list__item a#preview').attr('href', '/preview/' + $data.find(".mdl-list__item a#preview").attr('href'));

                //        }

                //    })
                //});

            }
        };
        WebSite.init();
    };
    $.fn.SiteFun = function (p) {
        $.WebSite(p);
    };
})(jQuery);