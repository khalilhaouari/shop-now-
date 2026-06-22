@echo off
echo ============================================
echo   Building ShopNow - E-Commerce App
echo ============================================

:: Add Maven to PATH if not already there
set "MVN_HOME=C:\maven\apache-maven-3.9.6"
set "PATH=%MVN_HOME%\bin;%PATH%"

echo.
echo [1/4] Building config-server...
cd config-server
call mvn clean package -DskipTests -q
if %errorlevel% neq 0 ( echo ERROR: config-server build failed & exit /b 1 )
cd ..

echo [2/4] Building eureka-server...
cd eureka-server
call mvn clean package -DskipTests -q
if %errorlevel% neq 0 ( echo ERROR: eureka-server build failed & exit /b 1 )
cd ..

echo [3/4] Building api-gateway...
cd api-gateway
call mvn clean package -DskipTests -q
if %errorlevel% neq 0 ( echo ERROR: api-gateway build failed & exit /b 1 )
cd ..

echo [4/4] Building product-service...
cd product-service
call mvn clean package -DskipTests -q
if %errorlevel% neq 0 ( echo ERROR: product-service build failed & exit /b 1 )
cd ..

echo.
echo ============================================
echo   All Spring Boot services built!
echo   Launching Docker Compose...
echo ============================================
docker-compose up --build
