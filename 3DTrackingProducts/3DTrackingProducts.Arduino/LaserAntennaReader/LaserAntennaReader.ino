/**
 * ESP8266 + JRT B605B laser rangefinder.
 *
 * Serves a small web page over WiFi that drives the laser and posts measured
 * distances to the API.
 *
 * NOTE: this sketch still implements the *trilateration* flow — two control
 * tags plus left/right/height measurements, posted to /api/tag2D/position and
 * /api/tag3D/position. That approach was abandoned; see the repository README
 * for the digital-twin flow that replaced it and what this needs to become.
 *
 * LASER MODULE: B605B from JRT
 * Power: 2.0V~3.3V, 300mA+;
 */
#define ON 'O'
#define OFF 'C'
#define AUTO_MODE 'D'
#define FAST_MODE 'F'
#define SLOW_MODE 'M'

#define Er01 "Power input too low, power voltage should >= 2.0V"
#define Er02 "Internal error, don't care"
#define Er03 "Module temperature is too low(< -20℃)"
#define Er04 "Module temperature is too high(> +40℃)"
#define Er05 "Target out of range"
#define Er06 "Measure result invalid"
#define Er07 "Background light too strong"
#define Er08 "Laser signal too weak"
#define Er09 "Laser signal too strong"
#define Er10 "Hardware fault 1"
#define Er11 "Hardware fault 2"
#define Er12 "Hardware fault 3"
#define Er13 "Hardware fault 4"
#define Er14 "Hardware fault 5"
#define Er15 "Laser signal not stable"
#define Er16 "Hardware fault 6"
#define Er17 "Hardware fault 7"

#define CMD_DELAY 2000

// Import required libraries
#include <ESP8266WiFi.h>
#include <ESP8266HTTPClient.h>
#include <ESP8266WebServer.h>
#include <ArduinoJson.h>
#include <Arduino_JSON.h>
#include <ArduinoJson.hpp>

// WiFi credentials and API address. Copy config.h.example to config.h and fill
// it in; config.h is gitignored so the password never reaches the repository.
#include "config.h"

String jsonBuffer;

const char* ssid = WIFI_SSID;
const char* password = WIFI_PASSWORD;

ESP8266WebServer server(80);

const char* host = API_HOST;
const int port = API_PORT;

String dist;
String inputString;

const char index_html[] PROGMEM = R"rawliteral(
<!DOCTYPE HTML><html>
<head>
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
  <style>
    html {
      font-family: -apple-system, BlinkMacSystemFont, sans-serif;
    }

    hr{
      width:20%;
    }

    .header{
      background: #5CE1E6;
      height: 100%;
      padding: 20px;
      color: #195B6A;
      display: flex;
      flex-direction: row;
      justify-content: space-between;
    }

    .main{
      display:flex;
      flex-direction: column;
      align-items:center;
      justify-content:center;
    }

    .btn-on{
      height: 50px;
      width: 50px;
      border-radius: 50%;
      background-color: green;
      cursor: pointer;
    }

    .btn-off{
      height: 50px;
      width: 50px;
      border-radius: 50%;
      background-color: red;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
    }

    .btn-2d{
      height: 50px;
      width: 50px;
      border-radius: 50%;
      background-color: orange;
      color: white;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
    }

    .hover:hover{
      transform: scale(1.1);
    }

    .esp-btn {
      background-color: #195B6A;
      border: none;
      color: white;
      padding: 16px 40px;
      font-size: 2vh;
      margin: 2px;
      border-radius: 8px;
      cursor: pointer;
      width: 20%;
      text-align: center;
      display: flex;
      justify-content: center;
    }

      .esp-btn:hover{
        color: #5CE1E6;
        align-items: baseline;
        transform: scale(1.1);
      }
  </style>
</head>
<body>
  <div class="header">
<div>ESP8266 Web Server</div>
<div>Instituto Politecnico de Leiria</div>
</div>
<div class="main">
<div style="display: flex; flex-direction: row; gap: 40px; box-sizing: border-box; padding: 10px;">
  <div class="btn-on hover" onclick="turnOnLaser()"></div>
  <div class="btn-off hover" onclick="turnOffLaser()"></div>
  <div class="btn-2d hover" style="text-align:center" onclick="toggle3D()"> 2D </div>

</div>

  <p id="tag1">Control Tag 1 Distance: ?</p>
  <p id="ts1">Timestamp: ?</p>
  <div class="esp-btn" onclick="firstControlTag()"> Control Tag 1 </div>

  <p id="tag2">Control Tag 2: ?</p>
  <p id="ts2">Timestamp: ?</p>
  <div class="esp-btn" onclick="secondControlTag()"> Control tag 2 </div>

  <p id="firstValue">First Measure: ?</p>
  <p id="date1">Timestamp: ?</p>
  <div class="esp-btn" onclick="firstMeasure()"> 1st Measure </div>

  <p id="secondValue">Second Measure: ?</p>
  <p id="date2">Timestamp: ?</p>
  <div class="esp-btn" onclick="secondMeasure()"> 2nd Measure </div>

  <p id="heightValue"></p>
  <p id="date3">Timestamp: ?</p>
  <div id="height1" class="esp-btn" onclick="heightMeasure()"> Height Measure </div>
  <div class="esp-btn" onclick="postMeasureData()"> Post to Api</div>
  </div>
<script>
  var distControlTag1;
  var distControlTag2;
  var tsControlTag1;
  var tsControlTag2;

  var distL;
  var distR;
  var distH;
  var timeStampL;
  var timeStampR;
  var timeStampH

  var _3dMeasure = true;

  function toggle3D() {
    const heightValue = document.getElementById("heightValue");
    const date3 = document.getElementById("date3");
    const height1 = document.getElementById("height1");

    if (heightValue.style.display === "none" || heightValue.style.display === "") {
        heightValue.style.display = "block";
        date3.style.display = "block";
        height1.style.display = "block";
        _3dMeasure = true;
    } else {
        heightValue.style.display = "none";
        date3.style.display = "none";
        height1.style.display = "none";
        _3dMeasure = false;
    }
}

  function turnOnLaser(){
    var xhr = new XMLHttpRequest();
    xhr.open("GET", "/laserOn", true);
    xhr.send();
  }

  function turnOffLaser(){
    var xhr = new XMLHttpRequest();
    xhr.open("GET", "/laserOff", true);
    xhr.send();
  }

  function firstControlTag(){
    var xhr = new XMLHttpRequest();
        xhr.onreadystatechange = function() {
          if (this.readyState == 4 && this.status == 200) {
            distControlTag1 = this.responseText;
            console.log(distControlTag1);
            document.getElementById('tag1').innerHTML = 'Control Tag 1: ' + distControlTag1 + ' m';
            tsControlTag1 = formatDateNow();
            document.getElementById('ts1').innerHTML = tsControlTag1;
          }
        };
        xhr.open("GET", "/measure", true);
        xhr.send();
  }

  function secondControlTag(){
    var xhr = new XMLHttpRequest();
        xhr.onreadystatechange = function() {
          if (this.readyState == 4 && this.status == 200) {
            distControlTag2 = this.responseText;
            console.log(distControlTag2);
            document.getElementById('tag2').innerHTML = 'Control Tag 2: ' + distControlTag2 + ' m';
            tsControlTag2 = formatDateNow();
            document.getElementById('ts2').innerHTML = tsControlTag2;
          }
        };
        xhr.open("GET", "/measure", true);
        xhr.send();
  }

  function firstMeasure() {
    var xhr = new XMLHttpRequest();
    xhr.onreadystatechange = function() {
      if (this.readyState == 4 && this.status == 200) {
        distL = this.responseText;
        console.log(distL);
        document.getElementById('firstValue').innerHTML = 'First Value: ' + distL + ' m';
        timeStampL = formatDateNow();
        document.getElementById('date1').innerHTML = timeStampL;
      }
    };
    xhr.open("GET", "/measure", true);
    xhr.send();
  }

  function secondMeasure() {
     var xhr = new XMLHttpRequest();
    xhr.onreadystatechange = function() {
      if (this.readyState == 4 && this.status == 200) {
        distR = this.responseText;
        console.log(distR);
        document.getElementById('secondValue').innerHTML = 'Second Value: '+ distR + ' m';
        timeStampR = formatDateNow();
        document.getElementById('date2').innerHTML = timeStampR;
      }
    };
    xhr.open("GET", "/measure", true);
    xhr.send();
  }

  function heightMeasure(){
    var xhr = new XMLHttpRequest();
    xhr.onreadystatechange = function() {
      if (this.readyState == 4 && this.status == 200) {
        distH = this.responseText;
        console.log(distH);
        document.getElementById('heightValue').innerHTML = 'Height Value:' + distH + ' m';
        timeStampH = formatDateNow();
        document.getElementById('date3').innerHTML = timeStampH;
      }
    };
    xhr.open("GET", "/measure", true);
    xhr.send();
  }

  function postMeasureData(){
    const xhr = new XMLHttpRequest();
    let data = {};
    if(_3dMeasure){
      data = {
        tsControlTag1: tsControlTag1,
        distanceCTag1: distControlTag1,

        tsControlTag2: tsControlTag2,
        distanceCTag2: distControlTag2,

        tsLeft: timeStampL,
        distanceLeft: distL,

        tsRight: timeStampR,
        distanceRight: distR,

        tsHeight: timeStampH,
        distanceHeight: distH,
      };
    }else{
       data = {
        tsControlTag1: tsControlTag1,
        distanceCTag1: distControlTag1,

        tsControlTag2: tsControlTag2,
        distanceCTag2: distControlTag2,

        tsLeft: timeStampL,
        distanceLeft: distL,

        tsRight: timeStampR,
        distanceRight: distR,
      };
    }

    xhr.onreadystatechange = function () {
      if (xhr.readyState === XMLHttpRequest.DONE) {
        if (xhr.status === 200) {
          const responseData = JSON.parse(xhr.responseText);
          console.log(responseData);
          // Process responseData here after successful POST
        } else {
          // Handle errors in case the POST request fails
          console.log("Erro");
        }
      }
    };

    if(_3dMeasure){
      xhr.open('POST', "/api/3d", true);
    }
    else{
      xhr.open('POST', "/api/2d", true);
    }

    xhr.setRequestHeader('Content-Type', 'application/json');
    xhr.send(JSON.stringify(data));
  }

  function formatDateNow() {
    const now = Date.now();
    const dateObj = new Date(now);

    const year = dateObj.getFullYear();
    const month = String(dateObj.getMonth() + 1).padStart(2, '0');
    const day = String(dateObj.getDate()).padStart(2, '0');
    const hour = String(dateObj.getHours()).padStart(2, '0');
    const minute = String(dateObj.getMinutes()).padStart(2, '0');
    const second = String(dateObj.getSeconds()).padStart(2, '0');
    const millisecond = String(dateObj.getMilliseconds()).padStart(3, '0');

    const formattedDate = `${year}-${month}-${day}T${hour}:${minute}:${second}.${millisecond}Z`;
    return formattedDate;
    }
</script>
</body>
</html>
)rawliteral";


void handleRoot() {
  server.send(200, "text/html", index_html);
}

void handleLaserOn(){
  Serial1.write(ON);  // Truns ON the laser
  server.send(200, "text/plain", "Laser On");
}

void handleLaserOff(){
  Serial1.write(OFF);  // Truns ON the laser
  server.send(200, "text/plain", "Laser Off");
}

void handleMeasure() {
  String distance = readDistance();
  distance = strtok(const_cast<char*>(distance.c_str()), ",");
  distance = strtok(const_cast<char*>(distance.c_str()), "m");
  server.send(200, "text/plain", distance);
}

void handlePostApi(bool _3dMeasure) {
  if (server.hasArg("plain")) {
    // Parse JSON payload
    DynamicJsonDocument doc(1024);
    DeserializationError error = deserializeJson(doc, server.arg("plain"));

    if (error) {
      server.send(400, "application/json", "{\"error\":\"Invalid JSON\"}");
    } else {
      // Access JSON data
      const char* tsControlTag1 = doc["tsControlTag1"];
      const char* distanceCTag1 = doc["distanceCTag1"];
      const char* tsControlTag2 = doc["tsControlTag2"];
      const char* distanceCTag2 = doc["distanceCTag2"];
      const char* tsLeft = doc["tsLeft"];
      const char* distanceLeft = doc["distanceLeft"];
      const char* tsRight = doc["tsRight"];
      const char* distanceRight = doc["distanceRight"];

      String response = "";
      if(_3dMeasure){
        const char* tsHeight = doc["tsHeight"];
        const char* distanceHeight = doc["distanceHeight"];

        response = postDataToWebApi(tsControlTag1, distanceCTag1, tsControlTag2, distanceCTag2, tsLeft, distanceLeft, tsRight, distanceRight, tsHeight, distanceHeight);
      }
      else{
        response = postDataToWebApi(tsControlTag1, distanceCTag1, tsControlTag2, distanceCTag2, tsLeft, distanceLeft, tsRight, distanceRight, "", "");
      }

      // Send response
      server.send(200, "application/json", response);
    }
  } else {
    server.send(400, "application/json", "{\"error\":\"Missing payload\"}");
  }
}

void setup() {
  Serial.begin(19200);  // Serial <-> Computer
  delay(10);

  Serial1.begin(19200, SERIAL_8N1);  // Serial <-> Laser Module: <speed->19200; databits->8; parity->None; stopbits->1;  Handshake->None>
  delay(10);

  // Connect to Wi-Fi
  WiFi.begin(ssid, password);
  while (WiFi.status() != WL_CONNECTED) {
    delay(1000);
    Serial.println("Connecting to WiFi..");
  }

  // Print ESP Local IP Address
  Serial.println(WiFi.localIP());

  // Route for root / web page
  server.on("/", handleRoot);

  // Route for measures
  server.on("/measure", handleMeasure);

  // Routes to post distances
  server.on("/api/2d", []() { handlePostApi(false); });
  server.on("/api/3d", []() { handlePostApi(true); });

  //Routes to turn on or off laser
  server.on("/laserOn", handleLaserOn);
  server.on("/laserOff", handleLaserOff);

  server.begin();
}


void loop() {
  server.handleClient();
}

String readDistance() {
  inputString.reserve(200);
  inputString = "";

  while (Serial.available() <= 0)  // Serial buffer is empty... Lets write!
  {
    Serial1.write(ON);  // Truns ON the laser
    delay(CMD_DELAY);
    delay(500);
    Serial.flush();
    Serial.print(Serial1.read());  // DEBUG -> Laser returns "-1" if error. Else "Brownout detector was triggered" (or ESP Guru Meditation Error ?)
  }


  Serial1.write(FAST_MODE);  // D for AUTO Measurements, NORMAL accuracy; M for SLOW measurements, HIGH accuracy; F for FAST measurements, LOW accuracy;
  delay(500);
  Serial.flush();
  Serial.print(Serial.read());  // DEBUG -> Laser returns "-1" if error.

  while (Serial.available())  // Concatenates the received strings till the buffer is empty.
  {
    char inChar = Serial.read();
    inputString += inChar;
  }

  /* THE RECEIVED STRING IS FORMATED AS:
     *  <MM>:<T><O>.<te><h><th>m,<SQ0><SQ1><SQ2><SQ3>
     *  MM: MEASUREMENT MODE
     *  T: TENS
     *  O: ONES
     *  te: TENTHS
     *  h: HUNDREDTHS
     *  th: THOUSANDTHS
     *  SQ: SIGNAL QUALITY
     *
     *  -> Smaller SQ value stands for more reliable distance result
     *  -> If the distance is no more than 10.000 m, the tens digit will be replace by a space character
     */
  Serial.print(inputString);
  delay(CMD_DELAY);

  //Serial1.write(OFF);  //Close Laser reader
    //Close Laser reader
  //delay(CMD_DELAY);
  //    delay(500);
  //    Serial1.flush();
  //    Serial.print(Serial1.read());   // DEBUG -> Laser returns "-1" if error.

  int pos = inputString.lastIndexOf(' ');
  String lastSubstring = inputString.substring(pos + 1);
  Serial1.write(ON);
  return lastSubstring;
}

String postDataToWebApi(String tsControlTag1, String distanceCTag1, String tsControlTag2, String distanceCTag2, String tsLeft, String distanceLeft, String tsRight, String distanceRight, String tsHeight, String distanceHeight) {
  Serial.println("Posting JSON data to server...");

  // Make an HTTP request
  WiFiClient client;
  HTTPClient http;

  // Construct the full URL
  String url = String(API_SCHEME) + "://" + String(host) + ":" + String(port)
             + (tsHeight != "" ? "/api/tag3D/position" : "/api/tag2D/position");

  http.begin(client, url);
  http.addHeader("Content-Type", "application/json");

  // Create a DynamicJsonDocument for building the JSON payload
  DynamicJsonDocument jsonPayload(256);  // Adjust the size as needed


  // Serialize the JSON payload to a string
  String jsonPayloadStr;
  serializeJson(jsonPayload, jsonPayloadStr);

  Serial.println(jsonPayloadStr);
  int httpResponseCode = http.POST(jsonPayloadStr);

  if (httpResponseCode > 0) {
    String response = http.getString();
    Serial.println("HTTP Response Code: " + String(httpResponseCode));
    Serial.println("Response: " + response);
  } else {
    Serial.println("Error: HTTP request failed");
    Serial.println(http.getString());
  }

  http.end();
  delay(5000);  // Wait 5 seconds before making the next request
  return jsonPayloadStr;
}
